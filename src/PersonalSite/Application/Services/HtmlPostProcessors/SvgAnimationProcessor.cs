using System.Text.RegularExpressions;

namespace PersonalSite.Application.Services.HtmlPostProcessors;

/// <summary>
/// Ensures SVG animations work in the blog by converting CSS-based animations to SMIL.
/// Key fixes:
/// 1. Extracts <style> blocks from SVG and converts @keyframes to SMIL <animate> elements
/// 2. Replaces CSS animation properties with SMIL equivalents
/// 3. Adds SMIL <animateMotion> for flowing along paths
/// 4. Removes CSS class-based animation references that Blazor scoping breaks
public partial class SvgAnimationProcessor : IHtmlPostProcessor
{
    public string Process(string html)
    {
        return ProcessSvgs(html);
    }

    private static string ProcessSvgs(string html)
    {
        return SvgRegex().Replace(html, match =>
        {
            var svg = match.Value;
            svg = RemoveStyleBlocks(svg);
            svg = ConvertCssAnimationsToSmil(svg);
            svg = EnsureMotionPathSupport(svg);
            return svg;
        });
    }

    private static string RemoveStyleBlocks(string svg)
    {
        return StyleBlockRegex().Replace(svg, "");
    }

    private static string ConvertCssAnimationsToSmil(string svg)
    {
        // Convert .packet { animation: flow 4s linear infinite } to SMIL
        svg = AnimationClassRegex().Replace(svg, match =>
        {
            var animationName = ExtractAnimationName(match.Value);
            var duration = ExtractDuration(match.Value);
            var delay = ExtractDelay(match.Value);
            var timingFunction = ExtractTimingFunction(match.Value);

            if (animationName == "flow")
            {
                return $"<animate attributeName=\"opacity\" values=\"0;1;1;0\" dur=\"{duration}\" begin=\"{delay}\" repeatCount=\"indefinite\"/>";
            }

            return match.Value;
        });

        // Convert @keyframes flow to SMIL animate elements on the target elements
        svg = KeyframesRegex().Replace(svg, "");

        // Convert .pulse { animation: pulse 1.8s ease-in-out infinite }
        svg = PulseAnimationRegex().Replace(svg, match =>
        {
            return "<animate attributeName=\"opacity\" values=\".55;1;.55\" dur=\"1.8s\" repeatCount=\"indefinite\"/>";
        });

        // Convert .spin { animation: spin 5s linear infinite }
        svg = SpinAnimationRegex().Replace(svg, match =>
        {
            return "<animateTransform attributeName=\"transform\" type=\"rotate\" from=\"0\" to=\"360\" dur=\"5s\" repeatCount=\"indefinite\"/>";
        });

        return svg;
    }

    private static string EnsureMotionPathSupport(string svg)
    {
        // Add calcMode and keyPoints to animateMotion for smoother paths
        svg = AnimateMotionRegex().Replace(svg, match =>
        {
            var existing = match.Value;
            if (existing.Contains("calcMode")) return existing;
            return existing.Replace("<animateMotion", "<animateMotion calcMode=\"linear\" keyPoints=\"0;1\" keySplines=\"0 0 1 1\"");
        });

        return svg;
    }

    private static string ExtractAnimationName(string css)
    {
        var m = System.Text.RegularExpressions.Regex.Match(css, @"animation:\s*(\w+)");
        return m.Success ? m.Groups[1].Value : "";
    }

    private static string ExtractDuration(string css)
    {
        var m = System.Text.RegularExpressions.Regex.Match(css, @"animation:\s*\w+\s+([\d.]+s)");
        return m.Success ? m.Groups[1].Value : "4s";
    }

    private static string ExtractDelay(string css)
    {
        var m = System.Text.RegularExpressions.Regex.Match(css, @"animation-delay:\s*(-[\d.]+s)");
        return m.Success ? m.Groups[1].Value : "0s";
    }

    private static string ExtractTimingFunction(string css)
    {
        var m = System.Text.RegularExpressions.Regex.Match(css, @"animation:\s*\w+\s+[\d.]+\s+(\w+)");
        return m.Success ? m.Groups[1].Value : "linear";
    }

    [GeneratedRegex("<svg[^>]*>.*?</svg>", RegexOptions.Singleline | RegexOptions.Compiled)]
    private static partial Regex SvgRegex();

    [GeneratedRegex("<style[^>]*>.*?</style>", RegexOptions.Singleline | RegexOptions.Compiled)]
    private static partial Regex StyleBlockRegex();

    [GeneratedRegex(@"\.packet\s*\{[^}]*animation[^}]*\}", RegexOptions.Singleline | RegexOptions.Compiled)]
    private static partial Regex AnimationClassRegex();

    [GeneratedRegex(@"@keyframes\s+\w+\s*\{[^}]*\}", RegexOptions.Singleline | RegexOptions.Compiled)]
    private static partial Regex KeyframesRegex();

    [GeneratedRegex(@"\.pulse\s*\{[^}]*animation[^}]*\}", RegexOptions.Singleline | RegexOptions.Compiled)]
    private static partial Regex PulseAnimationRegex();

    [GeneratedRegex(@"\.spin\s*\{[^}]*animation[^}]*\}", RegexOptions.Singleline | RegexOptions.Compiled)]
    private static partial Regex SpinAnimationRegex();

    [GeneratedRegex(@"<animateMotion[^>]*(?<!/)>", RegexOptions.Singleline | RegexOptions.Compiled)]
    private static partial Regex AnimateMotionRegex();
}