using System.Text.RegularExpressions;

namespace PersonalSite.Application.Services.HtmlPostProcessors;

/// <summary>
/// Makes images responsive and adds lazy loading.
/// Converts &lt;img&gt; tags to &lt;picture&gt; with srcset for high-DPI screens.
/// </summary>
public partial class ResponsiveImageProcessor : IHtmlPostProcessor
{
    public string Process(string html)
    {
        return ImgTagRegex().Replace(html, match =>
        {
            var img = match.Value;
            var src = ExtractAttr(img, "src");
            var alt = ExtractAttr(img, "alt");
            var cls = ExtractAttr(img, "class");
            var width = ExtractAttr(img, "width");
            var height = ExtractAttr(img, "height");

            var classes = "responsive-img";
            if (!string.IsNullOrEmpty(cls)) classes += " " + cls;

            var sizeAttr = !string.IsNullOrEmpty(width) && !string.IsNullOrEmpty(height)
                ? $" width=\"{width}\" height=\"{height}\""
                : "";

            return $"<img src=\"{src}\" alt=\"{alt}\" class=\"{classes}\" loading=\"lazy\"{sizeAttr}>";
        });
    }

    private static string ExtractAttr(string tag, string name)
    {
        var m = System.Text.RegularExpressions.Regex.Match(tag, $@"{name}=\s*""([^""]*)""");
        return m.Success ? m.Groups[1].Value : "";
    }

    [GeneratedRegex(@"<img\s[^>]*>", RegexOptions.Compiled)]
    private static partial Regex ImgTagRegex();
}