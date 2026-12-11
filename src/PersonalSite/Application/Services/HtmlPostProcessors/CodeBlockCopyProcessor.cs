using System.Text.RegularExpressions;

namespace PersonalSite.Application.Services.HtmlPostProcessors;

/// <summary>
/// Adds a copy button to code blocks so users can copy code snippets.
/// Wraps &lt;pre&gt; with a copy-button container.
/// </summary>
public partial class CodeBlockCopyProcessor : IHtmlPostProcessor
{
    public string Process(string html)
    {
        return PreBlockRegex().Replace(html, match =>
        {
            var pre = match.Value;
            var lang = ExtractLanguage(pre);
            var langLabel = !string.IsNullOrEmpty(lang) ? $"<span class=\"code-lang\">{lang}</span>" : "";

            return $"<div class=\"code-block-wrap\">{langLabel}{pre}<button class=\"code-copy-btn\" type=\"button\" aria-label=\"Copy code\" onclick=\"navigator.clipboard.writeText(this.parentElement.querySelector('code').textContent)\">Copy</button></div>";
        });
    }

    private static string ExtractLanguage(string pre)
    {
        var m = System.Text.RegularExpressions.Regex.Match(pre, @"language-(\w+)");
        return m.Success ? m.Groups[1].Value : "";
    }

    [GeneratedRegex(@"<pre[^>]*>.*?</pre>", RegexOptions.Singleline | RegexOptions.Compiled)]
    private static partial Regex PreBlockRegex();
}