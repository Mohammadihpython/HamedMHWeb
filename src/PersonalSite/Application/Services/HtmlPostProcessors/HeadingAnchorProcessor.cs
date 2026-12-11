using System.Text.RegularExpressions;

namespace PersonalSite.Application.Services.HtmlPostProcessors;

/// <summary>
/// Adds id attributes and anchor links to h2/h3 headings for deep linking.
/// Also generates TOC-friendly heading IDs.
/// </summary>
public partial class HeadingAnchorProcessor : IHtmlPostProcessor
{
    public string Process(string html)
    {
        return HeadingRegex().Replace(html, match =>
        {
            var tag = match.Groups[1].Value;
            var existingId = match.Groups[2].Value;
            var content = match.Groups[3].Value;

            var id = string.IsNullOrEmpty(existingId)
                ? GenerateId(content)
                : existingId;

            var anchorLink = $"<a class=\"heading-anchor\" href=\"#{id}\" aria-label=\"Link to {id}\">#</a>";

            return $"<{tag} id=\"{id}\" class=\"heading-with-anchor\">{content}{anchorLink}</{tag}>";
        });
    }

    private static string GenerateId(string text)
    {
        var cleaned = System.Text.RegularExpressions.Regex.Replace(text, @"<[^>]+>", "");
        cleaned = cleaned.ToLowerInvariant()
            .Replace(" ", "-")
            .Replace("!", "")
            .Replace("?", "")
            .Replace(".", "")
            .Replace(",", "");
        cleaned = System.Text.RegularExpressions.Regex.Replace(cleaned, @"[^\w\-]", "");
        return cleaned;
    }

    [GeneratedRegex(@"<(h[23])[^>]*\bid=""([^""]*)""[^>]*>(.*?)</\1>", RegexOptions.Singleline | RegexOptions.Compiled)]
    private static partial Regex HeadingRegex();
}