using System.Text.Encodings.Web;
using Markdig;
using Markdig.Parsers;
using Markdig.Renderers;
using Markdig.Renderers.Html;
using Markdig.Syntax;

namespace PersonalSite.Application.Services.MarkdownExtensions;

public class TimelineBlockExtension : IMarkdownExtension
{
    public void Setup(MarkdownPipelineBuilder pipeline) { pipeline.BlockParsers.AddIfNotAlready(new TimelineBlockParser()); }
    public void Setup(MarkdownPipeline pipeline, IMarkdownRenderer renderer) { renderer.ObjectRenderers.AddIfNotAlready(new TimelineBlockRenderer()); }
    private static void OnDocumentProcessed(MarkdownDocument document) { }
}

public class TimelineBlockParser : BlockParser
{
    public override BlockState TryOpen(BlockProcessor processor)
    {
        var line = processor.Line;
        var slice = line.Slice;
        var offset = line.Start;

        if (!MatchTripleBacktick(slice, ref offset)) return BlockState.None;

        var remaining = slice.ToString()[offset..].TrimStart();
        if (!remaining.StartsWith("timeline", StringComparison.OrdinalIgnoreCase)) return BlockState.None;

        var timeline = new TimelineBlock(this);
        processor.NewBlocks.Push(timeline);
        return BlockState.Continue;
    }

    public override BlockState TryContinue(BlockProcessor processor, Block block)
    {
        if (block is not TimelineBlock) return BlockState.None;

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

        var itemMatch = System.Text.RegularExpressions.Regex.Match(
            text[offset..], @"^(.+?)\s*[-–—]\s*(.+)");
        if (itemMatch.Success)
        {
            var date = itemMatch.Groups[1].Value.Trim();
            var content = itemMatch.Groups[2].Value.Trim();
            var item = new TimelineItemBlock(this) { Date = date, Content = content };
            processor.NewBlocks.Push(item);
            processor.Block = item;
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

public class TimelineBlock : ContainerBlock
{
    public TimelineBlock(BlockParser parser) : base(parser) { }
}

public class TimelineItemBlock : LeafBlock
{
    public TimelineItemBlock(BlockParser parser) : base(parser) { }
    public string Date { get; set; } = "";
    public string Content { get; set; } = "";
}

public class TimelineBlockRenderer : HtmlObjectRenderer<TimelineBlock>
{
    protected override void Write(HtmlRenderer renderer, TimelineBlock block)
    {
        renderer.Write("<div class=\"timeline\">");
        foreach (var child in block.Cast<TimelineItemBlock>())
        {
            if (child is TimelineItemBlock item)
            {
                renderer.Write("<div class=\"timeline-item\">");
                renderer.Write($"<div class=\"timeline-date\">{HtmlEncoder.Default.Encode(item.Date)}</div>");
                renderer.Write($"<div class=\"timeline-content\">{HtmlEncoder.Default.Encode(item.Content)}</div>");
                renderer.Write("</div>");
            }
        }
        renderer.Write("</div>");
    }
}