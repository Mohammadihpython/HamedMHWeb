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
    /// <summary>Raw HTML uploaded by the admin; rendered in a sandboxed frame.</summary>
    public string? DetailHtml { get; set; }
}
