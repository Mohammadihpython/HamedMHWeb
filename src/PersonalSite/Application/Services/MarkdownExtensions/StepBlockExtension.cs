using System.Text.Encodings.Web;
using Markdig;
using Markdig.Parsers;
using Markdig.Renderers;
using Markdig.Renderers.Html;
using Markdig.Syntax;

namespace PersonalSite.Application.Services.MarkdownExtensions;

public class StepBlockExtension : IMarkdownExtension
{
    public void Setup(MarkdownPipelineBuilder pipeline) { pipeline.BlockParsers.InsertBefore<FencedCodeBlockParser>(new StepBlockParser()); }
    public void Setup(MarkdownPipeline pipeline, IMarkdownRenderer renderer) { renderer.ObjectRenderers.AddIfNotAlready(new StepBlockRenderer()); }
}

public class StepBlockParser : BlockParser
{
    public StepBlockParser()
    {
        OpeningCharacters = new[] { '`' };
    }

    public override BlockState TryOpen(BlockProcessor processor)
    {
        var text = processor.Line.ToString();
        var ticks = CustomBlockHelpers.MatchTripleBacktick(text, processor.Start);
        if (ticks == 0) return BlockState.None;

        var remaining = text[(Math.Max(0, text.IndexOf('`')) + ticks)..].TrimStart();
        if (!remaining.StartsWith("steps", StringComparison.OrdinalIgnoreCase)) return BlockState.None;

        var block = new StepBlock(this);
        processor.Open(block);
        return BlockState.ContinueDiscard;
    }

    public override BlockState TryContinue(BlockProcessor processor, Block block)
    {
        if (block is not StepBlock container) return BlockState.None;
        var text = processor.Line.ToString();
        var offset = processor.Start;

        if (CustomBlockHelpers.MatchTripleBacktick(text, offset) >= 3)
            return BlockState.BreakDiscard;

        var stepMatch = System.Text.RegularExpressions.Regex.Match(
            text[Math.Max(0, text.IndexOf('`'))..], @"^\d+\.\s+(.+)$");
        if (stepMatch.Success)
        {
            var content = stepMatch.Groups[1].Value.Trim();
            var step = new StepItemBlock(this) { Content = content };
            container.Add(step);
            processor.Open(step);
            return BlockState.Continue;
        }

        return BlockState.Continue;
    }
}

public class StepBlock : ContainerBlock
{
    public StepBlock(BlockParser parser) : base(parser) { }
}

public class StepItemBlock : LeafBlock
{
    public StepItemBlock(BlockParser parser) : base(parser) { }
    public string Content { get; set; } = "";
}

public class StepBlockRenderer : HtmlObjectRenderer<StepBlock>
{
    protected override void Write(HtmlRenderer renderer, StepBlock block)
    {
        renderer.Write("<ol class=\"steps\">");
        foreach (var step in block.Cast<StepItemBlock>())
        {
            renderer.Write($"<li class=\"step-item\">{HtmlEncoder.Default.Encode(step.Content)}</li>");
        }
        renderer.Write("</ol>");
    }
}
