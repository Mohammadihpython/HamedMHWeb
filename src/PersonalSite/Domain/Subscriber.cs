namespace PersonalSite.Domain;

/// <summary>Email collected by the footer newsletter form (emails are sent manually for now).</summary>
public class Subscriber
{
    public int Id { get; set; }

    /// <summary>Stored lower-cased and unique — subscribing twice is a no-op.</summary>
    public string Email { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
}
