namespace PersonalSite.Components.Visualizations;

/// <summary>
/// Reusable animation engine for all visualizations.
/// Uses a cancellation token + generation id to prevent races.
/// No scattered Task.Delay; all timing is parameterized here.
/// </summary>
public interface IVisualizationAnimator
{
    /// <summary>Runs steps against a mutable state, calling <paramref name="onUpdate"/> after each.</summary>
    /// <param name="steps">Sequence of semantic events (activate cell, update counter, complete).</param>
    /// <param name="initialState">Starting visualization state.</param>
    /// <param name="onUpdate">Called synchronously after each step so Blazor can render.</param>
    /// <param name="token">Cancels when user switches mode rapidly.</param>
    /// <param name="generation">Current generation — if state has moved on, stop.</param>
    Task RunAsync(
        IReadOnlyList<VisualizationStep> steps,
        VisualizationState initialState,
        Action<VisualizationState> onUpdate,
        CancellationToken token,
        int generation);
}

public sealed class VisualizationAnimator : IVisualizationAnimator
{
    public async Task RunAsync(
        IReadOnlyList<VisualizationStep> steps,
        VisualizationState initialState,
        Action<VisualizationState> onUpdate,
        CancellationToken token,
        int generation)
    {
        var state = initialState;
        foreach (var step in steps)
        {
            token.ThrowIfCancellationRequested();
            if (state.Generation != generation) return; // race aborted

            state = ApplyStep(state, step);
            onUpdate(state);

            // Timing is the engine's responsibility — components only describe steps.
            await Task.Delay(step.DurationMs, token).ConfigureAwait(false);
        }
        token.ThrowIfCancellationRequested();
    }

    private static VisualizationState ApplyStep(VisualizationState s, VisualizationStep step)
    {
        return step switch
        {
            VisualizationStep.ActivateCell cell => s with
            {
                ActiveCells = s.ActiveCells.Union(new[] { new CellKey(cell.Row, cell.Column) }).ToHashSet(),
                CellsRead = s.CellsRead + 1,
                Progress = Math.Min(1.0, (double)(s.CellsRead + 1) / s.TotalCells),
            },
            VisualizationStep.ActivateRow r => s with
            {
                ActiveRows = s.ActiveRows.Union(new[] { r.Row }).ToHashSet(),
                CellsRead = s.CellsRead + 4, // approximate per-row in example
                Progress = Math.Min(1.0, (double)(s.CellsRead + 4) / s.TotalCells),
            },
            VisualizationStep.ActivateColumn col => s with
            {
                ActiveColumns = s.ActiveColumns.Union(new[] { col.Name }).ToHashSet(),
                CellsRead = s.CellsRead + 6,
                Progress = Math.Min(1.0, (double)(s.CellsRead + 6) / s.TotalCells),
            },
            VisualizationStep.DimAll => s with
            {
                ActiveCells = new HashSet<CellKey>(),
                ActiveColumns = new HashSet<string>(),
                ActiveRows = new HashSet<int>(),
                CellsRead = 0,
                Progress = 0,
            },
            VisualizationStep.SetRead sr => s with
            {
                CellsRead = sr.CellsRead,
                TotalCells = sr.TotalCells,
                Progress = Math.Min(1.0, (double)sr.CellsRead / sr.TotalCells),
            },
            VisualizationStep.Complete => s with
            {
                IsAnimating = false,
                Progress = 1.0,
                CellsRead = s.TotalCells,
            },
            _ => s
        } with { IsAnimating = step is not VisualizationStep.Complete && step is not VisualizationStep.DimAll ? true : s.IsAnimating };
    }
}
