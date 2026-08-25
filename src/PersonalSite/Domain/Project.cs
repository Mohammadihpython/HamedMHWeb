namespace PersonalSite.Domain;

public class Project
{
    public int Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Slug { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public List<string> TechStack { get; set; } = [];
    public string Category { get; set; } = "backend";
    public string IconName { get; set; } = "ti-server-2";
    public string? RepoUrl { get; set; }
    public string? DemoUrl { get; set; }
    public ProjectStatus Status { get; set; } = ProjectStatus.Active;
    public int Order { get; set; }
}

public enum ProjectStatus
{
    Active = 0,
    Archived = 1
}
