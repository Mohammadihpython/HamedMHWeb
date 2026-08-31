using Microsoft.AspNetCore.Components;

namespace PersonalSite.Components.Visualizations;

/// <summary>
/// Registry for visualization renderers — avoids a giant switch.
/// Each renderer declares its <see cref="Type"/> (the Markdown code-fence tag).
/// </summary>
public interface IBlogVisualizationRenderer
{
    string Type { get; }
    Type ComponentType { get; }
}

public sealed class VisualizationRegistry
{
    private readonly Dictionary<string, IBlogVisualizationRenderer> _map = new();
    public VisualizationRegistry(IEnumerable<IBlogVisualizationRenderer> renderers)
    {
        foreach (var r in renderers) _map[r.Type] = r;
    }

    public void Register(IBlogVisualizationRenderer renderer) => _map[renderer.Type] = renderer;
    public bool TryGet(string type, out IBlogVisualizationRenderer? r) => _map.TryGetValue(type, out r);
    public IEnumerable<IBlogVisualizationRenderer> All => _map.Values;
}

/// <summary>Concrete renderer descriptor wired in DI.</summary>
public sealed class InteractiveTableRenderer : IBlogVisualizationRenderer
{
    public string Type => "interactive-table";
    public Type ComponentType => typeof(PersonalSite.Components.Visualizations.InteractiveTable.InteractiveTableVisualization);
}