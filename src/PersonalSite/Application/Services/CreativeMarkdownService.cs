using System.Net;
using System.Text.RegularExpressions;
using Markdig;
using PersonalSite.Application.Services.HtmlPostProcessors;
using PersonalSite.Application.Services.MarkdownExtensions;
using PersonalSite.Domain;

namespace PersonalSite.Application.Services;

/// <summary>
/// Creative markdown engine: handles all markdown abilities plus custom creative syntax.
/// Features:
///   - All Markdig extensions (advanced, generic attributes, emoji, math, footnotes, citations, definitions, figures, yaml)
///   - Custom blocks: callout, spoiler, tabs, timeline, steps
///   - Custom inline: badge
///   - SVG SMIL animation fixer (CSS→SMIL conversion for Blazor compatibility)
///   - Responsive images with lazy loading
///   - Heading anchors with deep links
///   - Code block copy buttons
/// </summary>
public partial class CreativeMarkdownService : IMarkdownService
{
    private static readonly MarkdownPipeline Pipeline;
    private static readonly IHtmlPostProcessor[] PostProcessors;

    static CreativeMarkdownService()
    {
        Pipeline = new MarkdownPipelineBuilder()
            .UseAdvancedExtensions()
            .UseGenericAttributes()
            .UseEmojiAndSmiley()
            .UseYamlFrontMatter()
            .UseFootnotes()
            .UseCitations()
            .UseDefinitionLists()
            .UseFigures()
            .UseMathematics()
            .UseTaskLists()
            .UsePipeTables()
            .UseGridTables()
            .UseBootstrap()
            .UseCustomExtensions()
            .Build();

        PostProcessors = new IHtmlPostProcessor[]
        {
            new SvgAnimationProcessor(),
            new ResponsiveImageProcessor(),
            new HeadingAnchorProcessor(),
            new CodeBlockCopyProcessor()
        };
    }

    public string RenderToHtml(string markdown)
    {
        if (string.IsNullOrWhiteSpace(markdown)) return string.Empty;

        var withPlaceholders = ExtractVisualizationPlaceholders(markdown);
        var withCustomBlocks = withPlaceholders; // custom blocks are parsed by Markdig extensions (see UseCustomExtensions)
        var html = Markdown.ToHtml(withCustomBlocks, Pipeline);
        var enhanced = ApplyPostProcessors(html);
        return enhanced;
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

    private static string ExtractVisualizationPlaceholders(string md)
    {
        return Regex.Replace(md,
            @"```interactive-table\r?\n(.*?)```",
            m =>
            {
                var json = m.Groups[1].Value.Trim();
                var escaped = WebUtility.HtmlEncode(json);
                return $"<div class=\"viz-marker\" data-viz=\"interactive-table\" data-def=\"{escaped}\"></div>";
            },
            RegexOptions.Singleline);
    }

    private static string ExtractCustomBlocks(string md)
    {
        md = ExtractCalloutBlocks(md);
        md = ExtractSpoilerBlocks(md);
        md = ExtractTabBlocks(md);
        md = ExtractTimelineBlocks(md);
        md = ExtractStepBlocks(md);
        return md;
    }

    private static string ExtractCalloutBlocks(string md)
    {
        return Regex.Replace(md,
            @"```callout\s+(\w+)(?:\s+""([^""]*)"")?\r?\n(.*?)```",
            m =>
            {
                var type = m.Groups[1].Value.ToLowerInvariant();
                var title = m.Groups[2].Success ? m.Groups[2].Value : "";
                var content = WebUtility.HtmlEncode(m.Groups[3].Value);
                var titleAttr = !string.IsNullOrEmpty(title) ? $" data-title=\"{WebUtility.HtmlEncode(title)}\"" : "";
                return $"<div class=\"viz-marker\" data-viz=\"callout\" data-type=\"{type}\"{titleAttr} data-content=\"{content}\"></div>";
            },
            RegexOptions.Singleline);
    }

    private static string ExtractSpoilerBlocks(string md)
    {
        return Regex.Replace(md,
            @"```spoiler\s+""([^""]*)""\r?\n(.*?)```",
            m =>
            {
                var title = m.Groups[1].Value;
                var content = WebUtility.HtmlEncode(m.Groups[2].Value);
                return $"<div class=\"viz-marker\" data-viz=\"spoiler\" data-title=\"{WebUtility.HtmlEncode(title)}\" data-content=\"{content}\"></div>";
            },
            RegexOptions.Singleline);
    }

    private static string ExtractTabBlocks(string md)
    {
        return Regex.Replace(md,
            @"```tabs\r?\n(.*?)```",
            m =>
            {
                var content = WebUtility.HtmlEncode(m.Groups[1].Value);
                return $"<div class=\"viz-marker\" data-viz=\"tabs\" data-content=\"{content}\"></div>";
            },
            RegexOptions.Singleline);
    }

    private static string ExtractTimelineBlocks(string md)
    {
        return Regex.Replace(md,
            @"```timeline\r?\n(.*?)```",
            m =>
            {
                var content = WebUtility.HtmlEncode(m.Groups[1].Value);
                return $"<div class=\"viz-marker\" data-viz=\"timeline\" data-content=\"{content}\"></div>";
            },
            RegexOptions.Singleline);
    }

    private static string ExtractStepBlocks(string md)
    {
        return Regex.Replace(md,
            @"```steps\r?\n(.*?)```",
            m =>
            {
                var content = WebUtility.HtmlEncode(m.Groups[1].Value);
                return $"<div class=\"viz-marker\" data-viz=\"steps\" data-content=\"{content}\"></div>";
            },
            RegexOptions.Singleline);
    }

    private static string ApplyPostProcessors(string html)
    {
        foreach (var processor in PostProcessors)
        {
            html = processor.Process(html);
        }
        return html;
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

    [GeneratedRegex(@"<h([23])[^>]*\bid=""([^""]+)""[^>]*>(.*?)</h\1>", RegexOptions.Compiled | RegexOptions.Singleline)]
    private static partial Regex HeadingRegex();

    [GeneratedRegex(@"<[^>]+>")]
    private static partial Regex StripTags();

    private const int WordsPerMinute = 180;
}

/// <summary>Registers the custom creative blocks/inlines + their renderers on a pipeline.</summary>
public static class CreativeMarkdownPipelineExtensions
{
    public static MarkdownPipelineBuilder UseCustomExtensions(this MarkdownPipelineBuilder pipeline)
    {
        // Direct registration (not builder.Use): Setup(builder) runs immediately, so
        // BlockParsers.InsertBefore<FencedCodeBlockParser> sees the built-in parsers
        // that UseAdvancedExtensions already added. builder.Use() only queues the
        // extension and Setup(builder) would run later at Build() on a rebuilt list.
        new CalloutBlockExtension().Setup(pipeline);
        new SpoilerBlockExtension().Setup(pipeline);
        new TabBlockExtension().Setup(pipeline);
        new TimelineBlockExtension().Setup(pipeline);
        new StepBlockExtension().Setup(pipeline);
        new BadgeInlineExtension().Setup(pipeline);
        // Renderers must be registered at Build() time via Setup(pipeline, renderer),
        // so queue lightweight renderer-only extensions as well.
        pipeline.Use(new CalloutBlockExtension());
        pipeline.Use(new SpoilerBlockExtension());
        pipeline.Use(new TabBlockExtension());
        pipeline.Use(new TimelineBlockExtension());
        pipeline.Use(new StepBlockExtension());
        pipeline.Use(new BadgeInlineExtension());
        return pipeline;
    }
}
