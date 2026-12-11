using System.Text.Encodings.Web;
using Markdig;
using Markdig.Parsers;
using Markdig.Renderers;
using Markdig.Renderers.Html;
using Markdig.Syntax;

namespace PersonalSite.Application.Services.MarkdownExtensions;

public class StepBlockExtension : IMarkdownExtension
{
    public void Setup(MarkdownPipelineBuilder pipeline) { pipeline.BlockParsers.AddIfNotAlready(new StepBlockParser()); }
    public void Setup(MarkdownPipeline pipeline, IMarkdownRenderer renderer) { renderer.ObjectRenderers.AddIfNotAlready(new StepBlockRenderer()); }
    private static void OnDocumentProcessed(MarkdownDocument document) { }
}

public class StepBlockParser : BlockParser
{
    public override BlockState TryOpen(BlockProcessor processor)
    {
        var line = processor.Line;
        var slice = line.Slice;
        var offset = line.Start;

        if (!MatchTripleBacktick(slice, ref offset)) return BlockState.None;

        var remaining = slice.ToString()[offset..].TrimStart();
        if (!remaining.StartsWith("steps", StringComparison.OrdinalIgnoreCase)) return BlockState.None;

        var steps = new StepBlock(this);
        processor.NewBlocks.Push(steps);
        return BlockState.Continue;
    }

    public override BlockState TryContinue(BlockProcessor processor, Block block)
    {
        if (block is not StepBlock) return BlockState.None;

        var line = processor.Line;
        var slice = line.Slice;
        var offset = line.Start;
        var text = slice.ToString();

        if (offset < text.Length && text[offset] == '`')
        {
            int backtickCount = 0;
            while (offset < text.Length && text[offset] == '`') { backtickCount++; offset++; }
            if (backtickCount >= 3) return BlockState.BreakDiscard;
        }

        var stepMatch = System.Text.RegularExpressions.Regex.Match(
            text[offset..], @"^\d+\.\s+(.+)");
        if (stepMatch.Success)
        {
            var content = stepMatch.Groups[1].Value.Trim();
            var step = new StepItemBlock(this) { Content = content };
            processor.NewBlocks.Push(step);
            processor.Block = step;
            return BlockState.Continue;
        }

        return BlockState.None;
    }

    private static bool MatchTripleBacktick(string text, ref int offset)
    {
        if (offset >= text.Length || text[offset] != '`') return false;
        int start = offset;
        while (offset < text.Length && text[offset] == '`') offset++;
        return offset - start >= 3;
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
        foreach (var child in block.Cast<StepItemBlock>())
        {
            if (child is StepItemBlock step)
            {
                renderer.Write($"<li class=\"step-item\">{HtmlEncoder.Default.Encode(step.Content)}</li>");
            }
        }
        renderer.Write("</ol>");
    }
}