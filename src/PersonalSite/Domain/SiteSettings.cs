namespace PersonalSite.Domain;

public class SiteSettings
{
    public int Id { get; set; }
    public string GitHubUrl { get; set; } = "https://github.com";
    public string LinkedInUrl { get; set; } = "https://linkedin.com";
    public string? TwitterUrl { get; set; }
    public string? TelegramUrl { get; set; }
    public string? InstagramUrl { get; set; }
    public string? ProfileImageUrl { get; set; }
    public DateTime UpdatedAtUtc { get; set; }
}
