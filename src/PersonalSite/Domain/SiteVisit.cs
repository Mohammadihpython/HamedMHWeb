namespace PersonalSite.Domain;

/// <summary>
/// One raw page visit. Written in batches by the visit ingestion queue,
/// never inserted directly from a request.
/// </summary>
public class SiteVisit
{
    public long Id { get; set; }
    public string Path { get; set; } = string.Empty;

    /// <summary>SHA-256 of (ip + salt). Raw IPs are never stored.</summary>
    public string IpHash { get; set; } = string.Empty;
    public string UserAgent { get; set; } = string.Empty;
    public string? Country { get; set; }
    public string VisitorIdHash { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
}
