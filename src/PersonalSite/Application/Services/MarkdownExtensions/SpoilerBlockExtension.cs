using System.Text.Encodings.Web;
using Markdig;
using Markdig.Parsers;
using Markdig.Renderers;
using Markdig.Renderers.Html;
using Markdig.Syntax;

namespace PersonalSite.Application.Services.MarkdownExtensions;

public class SpoilerBlockExtension : IMarkdownExtension
{
    public void Setup(MarkdownPipelineBuilder pipeline) { pipeline.BlockParsers.AddIfNotAlready(new SpoilerBlockParser()); }
    public void Setup(MarkdownPipeline pipeline, IMarkdownRenderer renderer) { renderer.ObjectRenderers.AddIfNotAlready(new SpoilerBlockRenderer()); }
    private static void OnDocumentProcessed(MarkdownDocument document) { }
}

public class SpoilerBlockParser : BlockParser
{
    public override BlockState TryOpen(BlockProcessor processor)
    {
        var line = processor.Line;
        var slice = line.Slice;
        var offset = line.Start;

        if (!MatchTripleBacktick(slice, ref offset)) return BlockState.None;

        var remaining = slice.ToString()[offset..].TrimStart();
        if (!remaining.StartsWith("spoiler", StringComparison.OrdinalIgnoreCase)) return BlockState.None;

        var title = "Spoiler";
        var typePart = remaining["spoiler".Length..].TrimStart();
        if (!string.IsNullOrEmpty(typePart))
        {
            title = typePart.Trim('"').Trim('\'');
        }

        var spoiler = new SpoilerBlock(this) { Title = title };
        processor.NewBlocks.Push(spoiler);
        return BlockState.Continue;
    }

    private static bool MatchTripleBacktick(string text, ref int offset)
    {
        if (offset >= text.Length || text[offset] != '`') return false;
        int start = offset;
        while (offset < text.Length && text[offset] == '`') offset++;
        return offset - start >= 3;
    }
}

public class SpoilerBlock : LeafBlock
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