namespace PersonalSite.Components.Visualizations;

/// <summary>
/// Lifecycle of an in-flight visualization. Components observe the
/// <see cref="VisualizationState"/> record and re-render when it changes.
/// The state object is a record so equality is structural — Blazor will
/// skip re-renders when the next state is structurally identical to the
/// current one (e.g. an extra ActivateCell step that didn't actually
/// change anything).
/// </summary>
/// <param name="Generation">
/// Monotonic id incremented every time the user switches mode or resets.
/// Every async animation binds to the generation it was started under
/// and aborts when it sees a newer one — this is what prevents the
/// "click Row then Column quickly" race where two timelines interleave.
/// </param>
/// <param name="IsAnimating">True while steps are still being applied.</param>
/// <param name="ActiveCells">Cell coordinates (row, col) that are currently read.</param>
/// <param name="ActiveColumns">Whole columns currently read (column-oriented mode).</param>
/// <param name="ActiveRows">Whole rows currently read (row-oriented mode).</param>
/// <param name="CellsRead">Counter exposed to the UI ("disk read: N / M").</param>
/// <param name="TotalCells">Denominator for the progress bar and counter.</param>
/// <param name="Progress">0..1 progress for the linear bar.</param>
public sealed record VisualizationState(
    int Generation,
    bool IsAnimating,
    IReadOnlySet<CellKey> ActiveCells,
    IReadOnlySet<string> ActiveColumns,
    IReadOnlySet<int> ActiveRows,
    int CellsRead,
    int TotalCells,
    double Progress);

/// <summary>Coordinate of one cell inside the matrix.</summary>
public readonly record struct CellKey(int Row, int Column);

/// <summary>
/// A single semantic event in a visualization timeline. The animator
/// consumes a list of these and pushes a fresh
/// <see cref="VisualizationState"/> after each step.
///
/// The animation is declarative: components describe what should be true
/// at each beat, the engine decides pacing. This keeps component code
/// free of <c>Task.Delay</c> calls and lets a future visualization reuse
/// the same runtime.
/// </summary>
public abstract record VisualizationStep
{
    /// <summary>How long this beat should last in milliseconds.</summary>
    public int DurationMs { get; init; } = 220;

    public sealed record ActivateCell(int Row, int Column) : VisualizationStep;
    public sealed record ActivateRow(int Row) : VisualizationStep;
    public sealed record ActivateColumn(string Name) : VisualizationStep;
    public sealed record DimAll : VisualizationStep;
    public sealed record SetRead(int CellsRead, int TotalCells) : VisualizationStep;
    public sealed record Complete : VisualizationStep;
}