using System.Text.Encodings.Web;
using Markdig;
using Markdig.Parsers;
using Markdig.Renderers;
using Markdig.Renderers.Html;
using Markdig.Syntax;

namespace PersonalSite.Application.Services.MarkdownExtensions;

public class TabBlockExtension : IMarkdownExtension
{
    public void Setup(MarkdownPipelineBuilder pipeline) { pipeline.BlockParsers.InsertBefore<FencedCodeBlockParser>(new TabBlockParser()); }
    public void Setup(MarkdownPipeline pipeline, IMarkdownRenderer renderer) { renderer.ObjectRenderers.AddIfNotAlready(new TabBlockRenderer()); }
}

public class TabBlockParser : BlockParser
{
    public TabBlockParser()
    {
        OpeningCharacters = new[] { '`' };
    }

    public override BlockState TryOpen(BlockProcessor processor)
    {
        var text = processor.Line.ToString();
        var ticks = CustomBlockHelpers.MatchTripleBacktick(text, processor.Start);
        if (ticks == 0) return BlockState.None;

        var remaining = text[(Math.Max(0, text.IndexOf('`')) + ticks)..].TrimStart();
        if (!remaining.StartsWith("tabs", StringComparison.OrdinalIgnoreCase)) return BlockState.None;

        var block = new TabBlock(this);
        processor.Open(block);
        return BlockState.ContinueDiscard;
    }

    public override BlockState TryContinue(BlockProcessor processor, Block block)
    {
        if (block is not TabBlock container) return BlockState.None;
        var text = processor.Line.ToString();
        var offset = processor.Start;

        if (CustomBlockHelpers.MatchTripleBacktick(text, offset) >= 3)
            return BlockState.BreakDiscard;

        var tabMatch = System.Text.RegularExpressions.Regex.Match(
            text[Math.Max(0, text.IndexOf('`'))..], @"^:::tab\s+""([^""]+)""");
        if (tabMatch.Success)
        {
            var tabTitle = tabMatch.Groups[1].Value;
            var tab = new TabItemBlock(this) { Title = tabTitle };
            container.Add(tab);
            processor.Open(tab);
            return BlockState.ContinueDiscard;
        }

        return BlockState.Continue;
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
        var tabs = block.Cast<TabItemBlock>().ToList();
        renderer.Write("<div class=\"tabs\">");
        renderer.Write("<div class=\"tabs-nav\">");

        var index = 0;
        foreach (var tab in tabs)
        {
            var active = index == block.ActiveIndex ? " active" : "";
            renderer.Write($"<button class=\"tab-btn{active}\" onclick=\"switchTab(this)\">{HtmlEncoder.Default.Encode(tab.Title)}</button>");
            index++;
        }

        renderer.Write("</div><div class=\"tabs-content\">");

        index = 0;
        foreach (var tab in tabs)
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
