using System.Text.Encodings.Web;
using Markdig;
using Markdig.Parsers;
using Markdig.Renderers;
using Markdig.Renderers.Html;
using Markdig.Syntax;

namespace PersonalSite.Application.Services.MarkdownExtensions;

public class SpoilerBlockExtension : IMarkdownExtension
{
    public void Setup(MarkdownPipelineBuilder pipeline) { pipeline.BlockParsers.InsertBefore<FencedCodeBlockParser>(new SpoilerBlockParser()); }
    public void Setup(MarkdownPipeline pipeline, IMarkdownRenderer renderer) { renderer.ObjectRenderers.AddIfNotAlready(new SpoilerBlockRenderer()); }
}

public class SpoilerBlockParser : BlockParser
{
    public SpoilerBlockParser()
    {
        OpeningCharacters = new[] { '`' };
    }

    public override BlockState TryOpen(BlockProcessor processor)
    {
        var slice = processor.Line;
        var offset = processor.Start;
        var text = slice.ToString();
        var ticks = CustomBlockHelpers.MatchTripleBacktick(text, offset);
        if (ticks == 0) return BlockState.None;

        var remaining = text[(Math.Max(0, text.IndexOf('`')) + ticks)..].TrimStart();
        if (!remaining.StartsWith("spoiler", StringComparison.OrdinalIgnoreCase)) return BlockState.None;

        var title = "Spoiler";
        var typePart = remaining["spoiler".Length..].TrimStart();
        if (!string.IsNullOrEmpty(typePart))
        {
            title = typePart.Trim('"').Trim('\'');
        }

        var block = new SpoilerBlock(this) { Title = title };
        processor.Open(block);
        return BlockState.ContinueDiscard;
    }

    public override BlockState TryContinue(BlockProcessor processor, Block block)
    {
        if (block is not SpoilerBlock) return BlockState.None;
        var text = processor.Line.ToString();
        if (CustomBlockHelpers.MatchTripleBacktick(text, processor.Start) >= 3)
            return BlockState.BreakDiscard;
        return BlockState.Continue;
    }
}

public class SpoilerBlock : ContainerBlock
{
    public SpoilerBlock(BlockParser parser) : base(parser) { }
    public string Title { get; set; } = "Spoiler";
}

public class SpoilerBlockRenderer : HtmlObjectRenderer<SpoilerBlock>
{
    protected override void Write(HtmlRenderer renderer, SpoilerBlock block)
    {
        renderer.Write($"<details class=\"spoiler\"><summary>{HtmlEncoder.Default.Encode(block.Title)}</summary><div class=\"spoiler-body\">");
        renderer.WriteChildren(block);
        renderer.Write("</div></details>");
    }
}
