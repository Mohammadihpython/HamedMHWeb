using System.Net;
using System.Text.RegularExpressions;
using Markdig;
using PersonalSite.Domain;

namespace PersonalSite.Application.Services;

/// <summary>
/// Server-side markdown pipeline: renders HTML, extracts the table of contents
/// and calculates reading time so the frontend never contains content logic.
/// </summary>
public partial class MarkdownService : IMarkdownService
{
    // Persian prose reads at roughly 180-200 words per minute.
    private const int WordsPerMinute = 180;

    private static readonly MarkdownPipeline Pipeline = new MarkdownPipelineBuilder()
        // UseAdvancedExtensions bundles: pipe tables, grid tables, footnotes,
        // auto-identifiers (stable TOC ids), task lists (- [x]), emphasis extras
        // (subscript/superscript/strikethrough/inserted/marked), math (LaTeX),
        // diagrams (mermaid/sequence), media links (auto audio/video tags),
        // citations, definition lists, figures, fenced code, abbreviations,
        // and attributes ({#id .class} on headings/blocks).
        .UseAdvancedExtensions()
        .UseGenericAttributes() // {#id .class key=value} on any inline/block — used by posts
        .UseEmojiAndSmiley()
        .Build();

    [GeneratedRegex(@"<h([23])[^>]*\bid=""([^""]+)""[^>]*>(.*?)</h\1>", RegexOptions.Compiled | RegexOptions.Singleline)]
    private static partial Regex HeadingRegex();

    public string RenderToHtml(string markdown)
    {
        if (string.IsNullOrWhiteSpace(markdown)) return string.Empty;
        // Intercept visualization fences before Markdig renders them
        var withPlaceholders = ExtractVisualizationPlaceholders(markdown);
        var html = Markdown.ToHtml(withPlaceholders, Pipeline);
        // Re-insert visible placeholders (data embedded as JSON siblings)
        return html;
    }

    private static string ExtractVisualizationPlaceholders(string md)
    {
        // Strip interactive-table / flow-animation blocks and emit marker HTML
        // We keep mermaid untouched (handled by existing JS)
        var result = md;
        // Pattern: ```interactive-table
        // ...json...
        // ```
        // Replace with <div class="viz-marker" data-viz="interactive-table">...</div>
        // For this vertical slice we'll use a regex approach; in production use Markdig extension.
        return System.Text.RegularExpressions.Regex.Replace(result,
            @"```interactive-table\r?\n(.*?)```",
            m =>
            {
                var json = m.Groups[1].Value.Trim();
                // Escape for HTML attribute
                var escaped = System.Net.WebUtility.HtmlEncode(json);
                return $"<div class=\"viz-marker\" data-viz=\"interactive-table\" data-def=\"{escaped}\"></div>";
            },
            System.Text.RegularExpressions.RegexOptions.Singleline);
    }

    public List<TocEntry> ExtractTableOfContents(string renderedHtml)
    {
        if (string.IsNullOrEmpty(renderedHtml)) return [];

        var entries = new List<TocEntry>();
        foreach (Match match in HeadingRegex().Matches(renderedHtml))
        {
            var text = StripTags().Replace(match.Groups[3].Value, string.Empty).Trim();
            if (text.Length == 0) continue;
            entries.Add(new TocEntry
            {
                Id = match.Groups[2].Value,
                Text = text,
                Level = int.Parse(match.Groups[1].Value)
            });
        }

        return entries;
    }

    public int CalculateReadTimeMinutes(string markdown)
    {
        if (string.IsNullOrWhiteSpace(markdown)) return 1;
        var plainText = Markdig.Markdown.ToPlainText(markdown, Pipeline);
        var wordCount = CountWords(plainText);
        return Math.Max(1, (int)Math.Ceiling(wordCount / (double)WordsPerMinute));
    }

    public static int CountWords(string text)
    {
        var inWord = false;
        var count = 0;
        foreach (var ch in text)
        {
            if (char.IsWhiteSpace(ch))
            {
                inWord = false;
            }
            else if (!inWord)
            {
                inWord = true;
                count++;
            }
        }

        return count;
    }

    [GeneratedRegex(@"<[^>]+>")]
    private static partial Regex StripTags();
}
