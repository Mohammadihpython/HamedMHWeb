using System.Text.Encodings.Web;
using Markdig;
using Markdig.Parsers;
using Markdig.Renderers;
using Markdig.Renderers.Html;
using Markdig.Syntax;

namespace PersonalSite.Application.Services.MarkdownExtensions;

public class CalloutBlockExtension : IMarkdownExtension
{
    public void Setup(MarkdownPipelineBuilder pipeline) { pipeline.BlockParsers.InsertBefore<FencedCodeBlockParser>(new CalloutBlockParser()); }
    public void Setup(MarkdownPipeline pipeline, IMarkdownRenderer renderer) { renderer.ObjectRenderers.AddIfNotAlready(new CalloutBlockRenderer()); }
}

public class CalloutBlockParser : BlockParser
{
    public CalloutBlockParser()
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
        if (!remaining.StartsWith("callout", StringComparison.OrdinalIgnoreCase)) return BlockState.None;

        var typePart = remaining["callout".Length..].TrimStart();
        var type = "info";
        var title = "";
        if (!string.IsNullOrEmpty(typePart))
        {
            var spaceIdx = typePart.IndexOf(' ');
            if (spaceIdx >= 0)
            {
                type = typePart[..spaceIdx].ToLowerInvariant();
                title = typePart[(spaceIdx + 1)..].Trim('"').Trim('\'');
            }
            else type = typePart.Trim('"').Trim('\'').ToLowerInvariant();
        }

        var block = new CalloutBlock(this) { Type = type, Title = title };
        processor.Open(block);
        processor.NewBlocks.Push(block);
        System.Console.WriteLine($"[DBG open] parent={(block.Parent?.GetType().Name ?? "null")} type={type} title={title}");
        return BlockState.ContinueDiscard;
    }

    public override BlockState TryContinue(BlockProcessor processor, Block block)
    {
        if (block is not CalloutBlock) return BlockState.None;
        var text = processor.Line.ToString();
        var offset = processor.Start;
        var m = CustomBlockHelpers.MatchTripleBacktick(text, offset);
        System.Console.WriteLine($"[DBG continue] text='{text}' ticks={m}");
        if (m >= 3) return BlockState.BreakDiscard;
        return BlockState.Continue;
    }
}

public class CalloutBlock : ContainerBlock
{
    public CalloutBlock(BlockParser parser) : base(parser) { }
    public string Type { get; set; } = "info";
    public string Title { get; set; } = "";
}

public class CalloutBlockRenderer : HtmlObjectRenderer<CalloutBlock>
{
    protected override void Write(HtmlRenderer renderer, CalloutBlock block)
    {
        var typeClass = HtmlEncoder.Default.Encode(block.Type);
        var title = !string.IsNullOrEmpty(block.Title)
            ? $"<div class=\"callout-title\">{HtmlEncoder.Default.Encode(block.Title)}</div>"
            : "";
        renderer.Write($"<div class=\"callout callout-{typeClass}\">{title}<div class=\"callout-body\">");
        renderer.WriteChildren(block);
        renderer.Write("</div></div>");
    }
}
