namespace PersonalSite.Domain;

public class AboutMe
{
    public int Id { get; set; }
    public string Bio { get; set; } = string.Empty;
    public List<string> Skills { get; set; } = [];
    public List<WorkExperience> WorkExperiences { get; set; } = [];
    public List<string> Education { get; set; } = [];
    public string? ProfileImageUrl { get; set; }
    public DateTime UpdatedAtUtc { get; set; }
}

public class WorkExperience
{
    public string Period { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string? Company { get; set; }
    public string? Location { get; set; }
    /// <summary>Stable public id for /career/{key}; assigned on save, never reused.</summary>
    public string? Key { get; set; }
    /// <summary>Raw HTML uploaded by the admin; rendered in a sandboxed frame.</summary>
    public string? DetailHtml { get; set; }
    /// <summary>Optional classic script, injected into the served HTML.</summary>
    public string? DetailJs { get; set; }
    /// <summary>Optional stylesheet, injected into the served HTML.</summary>
    public string? DetailCss { get; set; }
}

public class SkillCategory
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Color { get; set; } = "#1F63D6";
    public int SortOrder { get; set; }
    public bool IsVisible { get; set; } = true;
    public List<SkillItem> Items { get; set; } = [];
}

public class SkillItem
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public int CategoryId { get; set; }
    public SkillCategory? Category { get; set; }
    public int SortOrder { get; set; }
    /// <summary>Optional; null means the category color.</summary>
    public string? Color { get; set; }
}
