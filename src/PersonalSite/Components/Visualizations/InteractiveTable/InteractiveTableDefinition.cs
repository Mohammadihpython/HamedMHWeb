namespace PersonalSite.Components.Visualizations;

/// <summary>
/// Strongly-typed definition for the row-vs-column storage visualization.
/// Parsed from the Markdown code-fence JSON. Nothing dynamic / object-based.
/// </summary>
public sealed record InteractiveTableDefinition : VisualizationDefinition
{
    public override string Type => "interactive-table";

    public string Title { get; init; } = "";
    public string Query { get; init; } = "";
    public List<TableColumn> Columns { get; init; } = new();
    public TableModes Modes { get; init; } = new();
    public string Result { get; init; } = "";
}

public sealed record TableColumn(string Name, List<object> Values);
public sealed record TableModes(TableModeRow Row = null!, TableModeColumn Column = null!);
public sealed record TableModeRow(string Label, int CellsRead);
public sealed record TableModeColumn(string Label, List<string> SelectedColumns, int CellsRead);