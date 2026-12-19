using System.IO;
using Automaton.Core.Detectors;
using Automaton.Core.Helpers;
using Automaton.Core.Infrastructure;
using Automaton.Core.Primitives;
using Automaton.Detectors;
using Automaton.Helpers;
using Automaton.ImageAnalysis;
using OpenCvSharp;
using Serilog;
using Point = OpenCvSharp.Point;
using Rect = OpenCvSharp.Rect;
using SampleImageProcessor = Automaton.ImageAnalysis.SampleImageProcessor;

namespace Automaton.ProjectDiscoveryStates;

internal sealed class DiscoverState(
    SampleImageProcessor sampleImageProcessor,
    ScreenCaptureService screenCaptureService,
    IAutomationInputController automationInputController,
    ClickTraceRecorder clickTraceRecorder,
    IGameActionService gameActionService,
    IDiscoveryGameActions discoveryGameActions,
    IAutomationClock automationClock,
    MaxSubmissionsPopupDetector maxSubmissionsPopupDetector,
    SlowDownPopupDetector slowDownPopupDetector,
    DowntimeDetector downtimeDetector,
    DiscoveryRateLimiter rateLimiter) : IProjectDiscoveryAutomationState
{
    private const int MaximumConsecutivePlayfieldMisses = 5;
    private const int HoverMs = 200;
    private const int SubmitResultMs = 5_000;
    private const int SubmitActivationMs = 1_500;

    private static readonly OverlayColor EnabledButtonSearchOverlayColor = OverlayColor.Yellow;
    private readonly ILogger m_Logger = Log.ForContext<DiscoverState>();
    public DiscoveryAutomationStateKind Kind => DiscoveryAutomationStateKind.Discover;

    public DiscoveryAutomationStateTransition Execute(ProjectDiscoveryAutomationContext context, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        if (context.LastAction == DiscoveryAutomationActionKind.LoginPilot)
        {
            m_Logger.Information("Activate Discovery Project window after login");
            discoveryGameActions.ToggleProjectDiscoveryWindow(cancellationToken);
            automationInputController.Delay(Delays.LoadWindowMs, cancellationToken);
        }

        ScreenCaptureAnalysisSummary captureSummary;
        using (var capture = screenCaptureService.CaptureCurrentScreen())
        {
            // A delayed submission response can arrive after the previous focused capture.
            if (DetectPopupRecovery(capture.Image, capture.CapturePath, capture.CapturePath) is { } pendingRecovery)
            {
                return pendingRecovery;
            }

            captureSummary = AnalyzeCurrentScreen(capture);
        }

        if (captureSummary.Analysis.Result.PlayfieldFound)
        {
            context.ConsecutivePlayfieldMisses = 0;
        }
        else
        {
            context.ConsecutivePlayfieldMisses++;

            // Restart Game if playfield was not found for five times in a row
            if (context.ConsecutivePlayfieldMisses >= MaximumConsecutivePlayfieldMisses)
            {
                m_Logger.Error("Playfield was not found for {Times} times in a row => Restarting", MaximumConsecutivePlayfieldMisses);
                gameActionService.QuitGame(cancellationToken);
                return new DiscoveryAutomationStateTransition(
                    Kind,
                    DiscoveryAutomationStateKind.StartingGame,
                    DiscoveryAutomationActionKind.StartGame,
                    captureSummary.CapturePath);
            }
        }

        LogDetectedAccuracy(captureSummary.AccuracyDetection, context.CurrentPilotIndex);

        // Polygons
        using (clickTraceRecorder.SuppressRecording())
        {
            ClickPolygonPoints(captureSummary.Analysis.Polygons, cancellationToken);
        }

        automationInputController.Delay(SubmitActivationMs, cancellationToken);

        var playfieldBounds = captureSummary.Analysis.PlayfieldDetection.Bounds;
        using var postPolygonCapture = screenCaptureService.CaptureCurrentScreenInMemory(".discovery-post-polygons");
        var enabledButtonDetection = EnabledButtonDetector.Detect(postPolygonCapture.Image, playfieldBounds);

        // Disabled Submit button most probably means overlapping polygons.
        if (!enabledButtonDetection.IsFound || enabledButtonDetection.ButtonBounds is null)
        {
            DrawEnabledButtonSearchOverlay(postPolygonCapture.Image, enabledButtonDetection);
            screenCaptureService.SaveCapture(postPolygonCapture);
            m_Logger.Warning("Enabled submit button was not detected after polygon clicking. Transitioning to overlap recovery");
            return new DiscoveryAutomationStateTransition(
                Kind,
                DiscoveryAutomationStateKind.RecoverOverlap,
                DiscoveryAutomationActionKind.RecoverOverlap,
                captureSummary.CapturePath);
        }

        FocusEnabledButton(enabledButtonDetection.ButtonBounds.Value, cancellationToken);

        // Wait before Submit click if we are too fast.
        DelayBeforeRateLimitedSubmit(cancellationToken);

        // Left-click the 'Submit' button.
        automationInputController.LeftClick(cancellationToken);
        rateLimiter.RecordSubmit(automationClock.LocalNow);
        automationInputController.Delay(SubmitResultMs, cancellationToken);

        // Take focused screen to trace the result of submission.
        var focusedCapturePath = CaptureFocusedScreenTrace(captureSummary, cancellationToken);

        using var focusedImage = Cv2.ImRead(focusedCapturePath);
        if (DetectPopupRecovery(focusedImage, focusedCapturePath, captureSummary.CapturePath) is { } recovery)
        {
            return recovery;
        }

        // Left-click the 'Continue' button.
        automationInputController.LeftClick(cancellationToken);
        automationInputController.Delay(Delays.MinimumClickMs, cancellationToken);

        // Left-click the next 'Continue' button.
        automationInputController.LeftClick(cancellationToken);

        var utcNow = automationClock.UtcNow;
        if (downtimeDetector.IsDowntimeImminent(utcNow))
        {
            m_Logger.Warning("Downtime imminent => quit game and request operating system shutdown. LocalNow={LocalNow}", automationClock.LocalNow);
            gameActionService.QuitGame(cancellationToken);
            return new DiscoveryAutomationStateTransition(
                Kind,
                DiscoveryAutomationStateKind.Recovery,
                DiscoveryAutomationActionKind.Shutdown,
                captureSummary.CapturePath);
        }

        return new DiscoveryAutomationStateTransition(
            Kind,
            Kind,
            DiscoveryAutomationActionKind.DiscoverAndSubmit,
            captureSummary.CapturePath);
    }

    private void ClickPolygonPoints(IReadOnlyList<Point[]> polygons, CancellationToken cancellationToken)
    {
        foreach (var polygon in polygons)
        {
            if (polygon.Length == 0)
            {
                continue;
            }

            foreach (var point in polygon)
            {
                automationInputController.MoveTo(point);
                automationInputController.LeftClick(cancellationToken, recordClick: false);
                automationInputController.Delay(Delays.MinimumClickMs, cancellationToken);
            }

            automationInputController.MoveTo(polygon[0]);
            automationInputController.LeftClick(cancellationToken, recordClick: false);
            automationInputController.Delay(Delays.MinimumClickMs, cancellationToken);
        }
    }

    private void LogDetectedAccuracy(AccuracyDetection detection, int pilotIndex)
    {
        if (detection.IsFound)
        {
            m_Logger.Information("Pilot {PilotIndex} accuracy = {Accuracy}", pilotIndex, detection.Text);
        }
    }

    private void FocusEnabledButton(Rect buttonBounds, CancellationToken cancellationToken)
    {
        var anchor = GeometryHelper.Center(buttonBounds);
        automationInputController.MoveTo(anchor);
        automationInputController.Delay(HoverMs, cancellationToken);
    }

    private string CaptureFocusedScreenTrace(ScreenCaptureAnalysisSummary captureSummary, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var focusedCapturePath = Path.Combine(
            captureSummary.CapturesDirectory,
            $"{Path.GetFileNameWithoutExtension(captureSummary.CapturePath)}.focused.png");
        screenCaptureService.CaptureCurrentScreenToFile(focusedCapturePath);
        return focusedCapturePath;
    }

    private void DelayBeforeRateLimitedSubmit(CancellationToken cancellationToken)
    {
        var delay = rateLimiter.GetDelayBeforeNextSubmit(automationClock.LocalNow);
        if (delay <= TimeSpan.Zero)
        {
            return;
        }

        m_Logger.Information("Waiting before submit because of rate limit. DelayMilliseconds={DelayMilliseconds}", (int)Math.Ceiling(delay.TotalMilliseconds));
        automationInputController.Delay((int)Math.Ceiling(delay.TotalMilliseconds), cancellationToken);
    }

    private static void DrawPopupDebugOverlay(string imagePath, PopupDetection detection, string label)
    {
        using var image = Cv2.ImRead(imagePath);
        if (image.Empty())
        {
            return;
        }

        DebugOverlay.Annotate(image, (detection.Bounds, OverlayColor.RedOrange));
        DebugOverlay.Label(image, label, OverlayColor.RedOrange);
        ImageFileWriter.WriteImage(imagePath, image);
    }

    private static void DrawEnabledButtonSearchOverlay(Mat image, EnabledButtonDetection detection)
    {
        if (image.Empty() || detection.SearchBounds is not { Width: > 0, Height: > 0 })
        {
            return;
        }

        DebugOverlay.Annotate(image, (detection.SearchBounds, EnabledButtonSearchOverlayColor));
        Cv2.PutText(
            image,
            $"score={detection.Score:0.000} hsvD={detection.HsvDistance:0.00}",
            new Point(detection.SearchBounds.X, Math.Max(25, detection.SearchBounds.Y - 10)),
            HersheyFonts.HersheySimplex,
            0.55,
            EnabledButtonSearchOverlayColor.ToScalar(),
            2,
            LineTypes.AntiAlias);
    }

    private DiscoveryAutomationStateTransition? DetectPopupRecovery(Mat image, string imagePath, string capturePath)
    {
        // Try to detect MaxSubmissions popup first.
        var maxSubmissionsPopupDetection = maxSubmissionsPopupDetector.Detect(image);
        if (maxSubmissionsPopupDetection.State == PopupState.MaxSubmissions)
        {
            DrawPopupDebugOverlay(imagePath, maxSubmissionsPopupDetection, "Maximum submissions popup detected");
            return new DiscoveryAutomationStateTransition(
                Kind,
                DiscoveryAutomationStateKind.RecoverMaxSubmissionsPopup,
                DiscoveryAutomationActionKind.RecoverMaxSubmissionsPopup,
                capturePath);
        }

        // Now try to detect SlowDown popup.
        var slowDownPopupDetection = slowDownPopupDetector.Detect(image);
        if (slowDownPopupDetection.State == PopupState.SlowDown)
        {
            DrawPopupDebugOverlay(imagePath, slowDownPopupDetection, "Slow down popup detected");
            return new DiscoveryAutomationStateTransition(
                Kind,
                DiscoveryAutomationStateKind.RecoverSlowDownPopup,
                DiscoveryAutomationActionKind.RecoverSlowDownPopup,
                capturePath);
        }

        return null;
    }

    private ScreenCaptureAnalysisSummary AnalyzeCurrentScreen(ScreenCaptureResult capture)
    {
        var capturesDirectory = TelemetryRootDirectory.GetCapturesDirectory();
        var analysis = sampleImageProcessor.AnalyzeImage(capture.Image, capture.CapturePath);
        var accuracyDetection = AccuracyDetector.Detect(capture.Image);
        var annotatedPath = ImageAnnotator.WriteAnnotatedOutput(capture.Image, analysis, capture.CapturePath);
        var resultWithAnnotatedPath = analysis.Result with { OutputPath = annotatedPath };
        var analysisWithAnnotatedPath = analysis with { Result = resultWithAnnotatedPath };
        return new ScreenCaptureAnalysisSummary(capturesDirectory, capture.CapturePath, analysisWithAnnotatedPath, accuracyDetection);
    }
}

internal sealed record ScreenCaptureAnalysisSummary(
    string CapturesDirectory,
    string CapturePath,
    SampleImageAnalysisResult Analysis,
    AccuracyDetection AccuracyDetection);