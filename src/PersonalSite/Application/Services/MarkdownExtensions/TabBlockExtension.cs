using System.Text.Encodings.Web;
using Markdig;
using Markdig.Parsers;
using Markdig.Renderers;
using Markdig.Renderers.Html;
using Markdig.Syntax;

namespace PersonalSite.Application.Services.MarkdownExtensions;

public class TabBlockExtension : IMarkdownExtension
{
    public void Setup(MarkdownPipelineBuilder pipeline) { pipeline.BlockParsers.AddIfNotAlready(new TabBlockParser()); }
    public void Setup(MarkdownPipeline pipeline, IMarkdownRenderer renderer) { renderer.ObjectRenderers.AddIfNotAlready(new TabBlockRenderer()); }
    private static void OnDocumentProcessed(MarkdownDocument document) { }
}

public class TabBlockParser : BlockParser
{
    public override BlockState TryOpen(BlockProcessor processor)
    {
        var line = processor.Line;
        var slice = line.Slice;
        var offset = line.Start;

        if (!MatchTripleBacktick(slice, ref offset)) return BlockState.None;

        var remaining = slice.ToString()[offset..].TrimStart();
        if (!remaining.StartsWith("tabs", StringComparison.OrdinalIgnoreCase)) return BlockState.None;

        var tabs = new TabBlock(this);
        processor.NewBlocks.Push(tabs);
        return BlockState.Continue;
    }

    public override BlockState TryContinue(BlockProcessor processor, Block block)
    {
        if (block is not TabBlock) return BlockState.None;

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

        var tabMatch = System.Text.RegularExpressions.Regex.Match(
            text[offset..], @"^:::tab\s+""([^""]+)""");
        if (tabMatch.Success)
        {
            var tabTitle = tabMatch.Groups[1].Value;
            var tab = new TabItemBlock(this) { Title = tabTitle };
            processor.NewBlocks.Push(tab);
            processor.Block = tab;
            return BlockState.Continue;
        }

        return BlockState.None;
    }

    public override bool Close(BlockProcessor processor, Block block)
    {
        // Always allow closing the tab container.
        return true;
    }

    private static bool MatchTripleBacktick(string text, ref int offset)
    {
        if (offset >= text.Length || text[offset] != '`') return false;
        int start = offset;
        while (offset < text.Length && text[offset] == '`') offset++;
        return offset - start >= 3;
    }
}

public class TabBlock : ContainerBlock
{
    public TabBlock(BlockParser parser) : base(parser) { }
    public int ActiveIndex { get; set; } = 0;
}

public class TabItemBlock : ContainerBlock
{
    public TabItemBlock(BlockParser parser) : base(parser) { }
    public string Title { get; set; } = "";
}

public class TabBlockRenderer : HtmlObjectRenderer<TabBlock>
{
    protected override void Write(HtmlRenderer renderer, TabBlock block)
    {
        renderer.Write("<div class=\"tabs\">");
        renderer.Write("<div class=\"tabs-nav\">");

        var index = 0;
        foreach (var tab in block.Cast<TabItemBlock>())
        {
            var active = index == block.ActiveIndex ? " active" : "";
            renderer.Write($"<button class=\"tab-btn{active}\" onclick=\"switchTab(this)\">{HtmlEncoder.Default.Encode(tab.Title)}</button>");
            index++;
        }

        renderer.Write("</div><div class=\"tabs-content\">");

        index = 0;
        foreach (var tab in block.Cast<TabItemBlock>())
        {
            var active = index == block.ActiveIndex ? " active" : "";
            renderer.Write($"<div class=\"tab-pane{active}\">");
            renderer.WriteChildren(tab);
            renderer.Write("</div>");
            index++;
        }

        renderer.Write("</div></div>");
    }
}
