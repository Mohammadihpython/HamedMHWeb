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
        .UseAdvancedExtensions() // includes fenced code blocks + auto-identifiers for headings -> stable TOC ids
        .UseEmojiAndSmiley()
        .Build();

    [GeneratedRegex(@"<h([23])[^>]*\bid=""([^""]+)""[^>]*>(.*?)</h\1>", RegexOptions.Compiled | RegexOptions.Singleline)]
    private static partial Regex HeadingRegex();

    public string RenderToHtml(string markdown) =>
        string.IsNullOrWhiteSpace(markdown) ? string.Empty : Markdown.ToHtml(markdown, Pipeline);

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
