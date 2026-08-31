using Microsoft.AspNetCore.Components;

namespace PersonalSite.Components.Visualizations;

/// <summary>
/// A visualization described by a code fence in Markdown. The author's
/// Markdown is the source of truth — the Blazor component is a renderer.
/// Strongly typed so we never deserialize into <c>object</c> at render time.
/// </summary>
public abstract record VisualizationDefinition
{
    /// <summary>The code-fence language tag (e.g. <c>interactive-table</c>).</summary>
    public abstract string Type { get; }
}

/// <summary>
/// Abstract base for the renderer side. A renderer is a normal Blazor
/// component that receives a typed <see cref="VisualizationDefinition"/>
/// and produces the interactive UI for it.
/// </summary>
public abstract class VisualizationRendererBase : ComponentBase
{
    [Parameter, EditorRequired] public VisualizationDefinition Definition { get; set; } = default!;
}

/// <summary>
/// Authoring contract: given a parsed definition (typed), the renderer
/// produces the list of timeline beats the animation engine should
/// execute. Keeping authoring on the renderer means the engine stays
/// generic — every visualization decides its own choreography.
/// </summary>
public interface IVisualizationChoreography
{
    /// <summary>Total cells in the matrix (used for the progress denominator).</summary>
    int TotalCells { get; }

    /// <summary>Steps the engine should run, in order.</summary>
    IReadOnlyList<VisualizationStep> BuildSteps(string modeId);
}