namespace PersonalSite.Domain;

public class BlogCategory
{
    public int Id { get; set; }

    public string Name { get; set; } = string.Empty;

    /// <summary>URL-friendly unique identifier.</summary>
    public string Slug { get; set; } = string.Empty;

    /// <summary>Optional short tagline for the category page header.</summary>
    public string? Description { get; set; }

    /// <summary>Accent color for chips, e.g. "#2563eb".</summary>
    public string? AccentColor { get; set; }

    /// <summary>Lucide / Tabler icon name (used for the chip glyph).</summary>
    public string? IconName { get; set; }

    public int Order { get; set; }

    public List<BlogPost> Posts { get; set; } = [];
}
