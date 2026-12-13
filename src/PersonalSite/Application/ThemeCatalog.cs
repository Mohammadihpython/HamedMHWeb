namespace PersonalSite.Application;

/// <summary>One selectable color palette. The CSS for the id lives in app.css.</summary>
public sealed record ThemePalette(string Id, string Name, string LightBg, string DarkBg);

/// <summary>The palettes the admin can pick from. Ids must match the CSS blocks.</summary>
public static class ThemeCatalog
{
    public const string Default = "sage";

    public static readonly IReadOnlyList<ThemePalette> All =
    [
        new("sage", "سبز ساج", "#F3F5F1", "#0C3B2E"),
        new("midnight", "نیمه‌شب", "#F4F4F7", "#151F30")
    ];

    public static ThemePalette Get(string? id) =>
        All.FirstOrDefault(p => string.Equals(p.Id, id, StringComparison.OrdinalIgnoreCase)) ?? All[0];

    public static bool IsValid(string? id) =>
        All.Any(p => string.Equals(p.Id, id, StringComparison.OrdinalIgnoreCase));
}
