namespace PersonalSite.Application;

/// <summary>
/// Category colors are stored as hex, but the three default colors are semantic:
/// language, web and data must follow the active palette. This maps the stored
/// defaults to CSS custom properties and leaves any custom color untouched.
/// </summary>
public static class ColorTokens
{
    private static readonly Dictionary<string, string> Defaults = new(StringComparer.OrdinalIgnoreCase)
    {
        ["#4A7350"] = "var(--sage-text)",
        ["#0C3B2E"] = "var(--primary)",
        ["#8A5F2E"] = "var(--tan-text)"
    };

    /// <summary>Returns a CSS color: a palette token for a default, else the stored value.</summary>
    public static string? Resolve(string? color)
    {
        if (string.IsNullOrWhiteSpace(color)) return color;
        var value = color.Trim();
        return Defaults.TryGetValue(value, out var token) ? token : value;
    }
}
