namespace LinkPulse.Server.Models;

public class Link
{
    public Guid Id { get; set; }
    public required string OwnerId { get; set; }
    public required string Slug { get; set; }
    public required string OriginalUrl { get; set; }
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset? ExpiresAt { get; set; }
    public bool IsActive { get; set; } = true;

    public ICollection<Click> Clicks { get; set; } = new List<Click>();
}
