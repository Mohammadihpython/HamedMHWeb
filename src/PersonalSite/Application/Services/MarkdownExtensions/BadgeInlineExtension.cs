using System.Text.Encodings.Web;
using Markdig;
using Markdig.Helpers;
using Markdig.Parsers;
using Markdig.Parsers.Inlines;
using Markdig.Renderers;
using Markdig.Renderers.Html;
using Markdig.Syntax;
using Markdig.Syntax.Inlines;

namespace PersonalSite.Application.Services.MarkdownExtensions;

public class BadgeInlineExtension : IMarkdownExtension
{
    public void Setup(MarkdownPipelineBuilder pipeline)
    {
        pipeline.InlineParsers.InsertBefore<LinkInlineParser>(new BadgeInlineParser());
    }
    public void Setup(MarkdownPipeline pipeline, IMarkdownRenderer renderer) { renderer.ObjectRenderers.AddIfNotAlready(new BadgeInlineRenderer()); }
}

public class BadgeInlineParser : InlineParser
{
    public BadgeInlineParser()
    {
        OpeningCharacters = new[] { '[', '!' };
    }

    public override bool Match(InlineProcessor processor, ref StringSlice slice)
    {
        var remaining = slice.ToString();

        if (!remaining.StartsWith("[badge", StringComparison.Ordinal)) return false;

        var match = System.Text.RegularExpressions.Regex.Match(remaining, @"^\[badge\s+(\w+)\](.+?)\[\/badge\]", System.Text.RegularExpressions.RegexOptions.Singleline);
        if (!match.Success) return false;

        var type = match.Groups[1].Value.ToLowerInvariant();
        var text = match.Groups[2].Value;

        processor.Inline = new BadgeInline { Type = type, Text = text };
        slice.Start += match.Length;
        return true;
    }
}

public class BadgeInline : Inline
{
    public BadgeInline() { }
    public string Type { get; set; } = "info";
    public string Text { get; set; } = "";
}

public class BadgeInlineRenderer : HtmlObjectRenderer<BadgeInline>
{
    protected override void Write(HtmlRenderer renderer, BadgeInline badge)
    {
        renderer.Write($"<span class=\"badge badge-{HtmlEncoder.Default.Encode(badge.Type)}\">{HtmlEncoder.Default.Encode(badge.Text)}</span>");
    }
}