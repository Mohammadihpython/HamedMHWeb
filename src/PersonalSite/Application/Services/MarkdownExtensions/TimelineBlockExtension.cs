using System.Text.Encodings.Web;
using Markdig;
using Markdig.Parsers;
using Markdig.Renderers;
using Markdig.Renderers.Html;
using Markdig.Syntax;

namespace PersonalSite.Application.Services.MarkdownExtensions;

public class TimelineBlockExtension : IMarkdownExtension
{
    public void Setup(MarkdownPipelineBuilder pipeline) { pipeline.BlockParsers.InsertBefore<FencedCodeBlockParser>(new TimelineBlockParser()); }
    public void Setup(MarkdownPipeline pipeline, IMarkdownRenderer renderer) { renderer.ObjectRenderers.AddIfNotAlready(new TimelineBlockRenderer()); }
}

public class TimelineBlockParser : BlockParser
{
    public TimelineBlockParser()
    {
        OpeningCharacters = new[] { '`' };
    }

    public override BlockState TryOpen(BlockProcessor processor)
    {
        var text = processor.Line.ToString();
        var ticks = CustomBlockHelpers.MatchTripleBacktick(text, processor.Start);
        if (ticks == 0) return BlockState.None;

        var remaining = text[(Math.Max(0, text.IndexOf('`')) + ticks)..].TrimStart();
        if (!remaining.StartsWith("timeline", StringComparison.OrdinalIgnoreCase)) return BlockState.None;

        var block = new TimelineBlock(this);
        processor.Open(block);
        return BlockState.ContinueDiscard;
    }

    public override BlockState TryContinue(BlockProcessor processor, Block block)
    {
        if (block is not TimelineBlock container) return BlockState.None;
        var text = processor.Line.ToString();
        var offset = processor.Start;

        if (CustomBlockHelpers.MatchTripleBacktick(text, offset) >= 3)
            return BlockState.BreakDiscard;

        var itemMatch = System.Text.RegularExpressions.Regex.Match(
            text[Math.Max(0, text.IndexOf('`'))..], @"^(.+?)\s*[-–—]\s*(.+)$");
        if (itemMatch.Success)
        {
            var date = itemMatch.Groups[1].Value.Trim();
            var content = itemMatch.Groups[2].Value.Trim();
            var item = new TimelineItemBlock(this) { Date = date, Content = content };
            container.Add(item);
            processor.Open(item);
            return BlockState.Continue;
        }

        return BlockState.Continue;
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
        foreach (var item in block.Cast<TimelineItemBlock>())
        {
            renderer.Write("<div class=\"timeline-item\">");
            renderer.Write($"<div class=\"timeline-date\">{HtmlEncoder.Default.Encode(item.Date)}</div>");
            renderer.Write($"<div class=\"timeline-content\">{HtmlEncoder.Default.Encode(item.Content)}</div>");
            renderer.Write("</div>");
        }
        renderer.Write("</div>");
    }
}
