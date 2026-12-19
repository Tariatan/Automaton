namespace Automaton.ProjectDiscoveryStates;

internal readonly record struct DiscoveryAutomationProgress(DiscoveryAutomationStateKind State, int PilotIndex);

internal sealed class ProjectDiscoveryAutomationContext(
    int initialPilotIndex,
    IProgress<DiscoveryAutomationProgress>? progress = null)
{
    public int CurrentPilotIndex { get; set; } = initialPilotIndex;
    public int ConsecutivePlayfieldMisses { get; set; }
    public DiscoveryAutomationActionKind LastAction { get; set; }

    public void ReportState(DiscoveryAutomationStateKind state) =>
        progress?.Report(new DiscoveryAutomationProgress(state, CurrentPilotIndex));
}