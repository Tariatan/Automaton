using Automaton.Core.Helpers;
using Automaton.Detectors;
using Automaton.Helpers;
using Automaton.ProjectDiscoveryStates;
using Automaton.Tests.Stubs;
using OpenCvSharp;
using SampleImageProcessor = Automaton.ImageAnalysis.SampleImageProcessor;

namespace Automaton.Tests.ProjectDiscoveryStates;

[Collection(CurrentDirectorySensitiveCollection.Name)]
public sealed class DiscoverStateTests
{
    [Fact]
    public void Execute_DowntimeIsImminent_QuitsGameWithoutStoringPostPolygonCapture()
    {
        // Arrange
        using var workspace = new TemporaryDirectory();
        var currentDirectory = Directory.GetCurrentDirectory();
        var automationInputController = new StubAutomationInputController();
        var gameActionService = new StubGameActionService();
        var automationClock = new StubAutomationClock(new DateTime(2026, 5, 2, 18, 45, 0, DateTimeKind.Utc));
        DiscoveryAutomationStateTransition transition;

        Directory.SetCurrentDirectory(workspace.Path);
        try
        {
            var state = BuildState(
                automationInputController,
                gameActionService,
                automationClock,
                new DowntimeDetector(new TimeOnly(19, 0), TimeSpan.FromMinutes(20)));

            // Act
            transition = state.Execute(
                new ProjectDiscoveryAutomationContext(1),
                CancellationToken.None);
        }
        finally
        {
            Directory.SetCurrentDirectory(currentDirectory);
        }

        // Assert
        Assert.Equal(DiscoveryAutomationStateKind.Discover, transition.State);
        Assert.Equal(DiscoveryAutomationStateKind.Recovery, transition.NextState);
        Assert.Equal(DiscoveryAutomationActionKind.Shutdown, transition.Action);
        Assert.True(gameActionService.QuitGameCalled);
        Assert.Empty(Directory.EnumerateFiles(Path.Combine(workspace.Path, "captures"), "*discovery-post-polygons.png"));
    }

    [Fact]
    public void Execute_EnabledButtonMissing_StoresPostPolygonCaptureAndTransitionsToRecoverOverlap()
    {
        // Arrange
        using var workspace = new TemporaryDirectory();
        var currentDirectory = Directory.GetCurrentDirectory();
        var automationInputController = new StubAutomationInputController();
        var gameActionService = new StubGameActionService();
        var automationClock = new StubAutomationClock();
        DiscoveryAutomationStateTransition transition;

        Directory.SetCurrentDirectory(workspace.Path);
        try
        {
            var state = BuildState(
                automationInputController,
                gameActionService,
                automationClock,
                new DowntimeDetector(),
                BuildOverlapCaptureSequence());

            // Act
            transition = state.Execute(
                new ProjectDiscoveryAutomationContext(1),
                CancellationToken.None);
        }
        finally
        {
            Directory.SetCurrentDirectory(currentDirectory);
        }

        // Assert
        Assert.Equal(DiscoveryAutomationStateKind.Discover, transition.State);
        Assert.Equal(DiscoveryAutomationStateKind.RecoverOverlap, transition.NextState);
        Assert.Equal(DiscoveryAutomationActionKind.RecoverOverlap, transition.Action);
        Assert.Single(Directory.EnumerateFiles(Path.Combine(workspace.Path, "captures"), "*discovery-post-polygons.png"));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Execute_PopupPresentOnEntry_RecoversBeforePlayfieldRestartOrClicks(bool maximumSubmissions)
    {
        // Arrange
        using var workspace = new TemporaryDirectory();
        var currentDirectory = Directory.GetCurrentDirectory();
        var input = new StubAutomationInputController();
        var game = new StubGameActionService();
        var context = new ProjectDiscoveryAutomationContext(1) { ConsecutivePlayfieldMisses = 4 };
        Directory.SetCurrentDirectory(workspace.Path);
        try
        {
            var state = BuildState(input, game, new StubAutomationClock(), new DowntimeDetector(),
                maximumSubmissions
                    ? SyntheticDiscoveryImageFactory.LoadMaximumSubmissionsPopupImage
                    : SyntheticDiscoveryImageFactory.LoadSlowDownPopupImage);

            // Act
            var transition = state.Execute(context, CancellationToken.None);

            // Assert
            Assert.Equal(maximumSubmissions
                ? DiscoveryAutomationStateKind.RecoverMaxSubmissionsPopup
                : DiscoveryAutomationStateKind.RecoverSlowDownPopup, transition.NextState);
            Assert.Equal(maximumSubmissions
                ? DiscoveryAutomationActionKind.RecoverMaxSubmissionsPopup
                : DiscoveryAutomationActionKind.RecoverSlowDownPopup, transition.Action);
            Assert.Equal(4, context.ConsecutivePlayfieldMisses);
            Assert.False(game.QuitGameCalled);
            Assert.Equal(0, input.ClickCount);
            Assert.Empty(input.MoveTargets);
        }
        finally
        {
            Directory.SetCurrentDirectory(currentDirectory);
        }
    }

    private static DiscoverState BuildState(
        StubAutomationInputController automationInputController,
        StubGameActionService gameActionService,
        StubAutomationClock automationClock,
        DowntimeDetector downtimeDetector,
        Func<Mat>? captureSequence = null)
    {
        var clickTraceRecorder = new ClickTraceRecorder();
        var screenCaptureService = new ScreenCaptureService(
            new StubScreenCaptureProvider(captureSequence ?? BuildCaptureSequence()),
            clickTraceRecorder);
        return new DiscoverState(
            new SampleImageProcessor(),
            screenCaptureService,
            automationInputController,
            clickTraceRecorder,
            gameActionService,
            new StubDiscoveryGameActions(),
            automationClock,
            new MaxSubmissionsPopupDetector(),
            new SlowDownPopupDetector(),
            downtimeDetector,
            new DiscoveryRateLimiter());
    }

    private static Func<Mat> BuildCaptureSequence()
    {
        var captureFactories = new Queue<Func<Mat>>([
            SyntheticDiscoveryImageFactory.LoadTwoClusterImage,
            () => ScreenshotLoader.LoadOrSkip("Discovery/submit_enabled.png"),
            () => ScreenshotLoader.LoadOrSkip("Discovery/submit_enabled.png")
        ]);

        return () => captureFactories.Count > 1
            ? captureFactories.Dequeue()()
            : captureFactories.Peek()();
    }

    private static Func<Mat> BuildOverlapCaptureSequence()
    {
        var captureFactories = new Queue<Func<Mat>>([
            SyntheticDiscoveryImageFactory.LoadTwoClusterImage,
            () => new Mat(new Size(1200, 900), MatType.CV_8UC3, Scalar.Black)
        ]);

        return () => captureFactories.Count > 1
            ? captureFactories.Dequeue()()
            : captureFactories.Peek()();
    }
}