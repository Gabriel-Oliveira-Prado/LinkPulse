namespace LinkPulse.Server.Models;

public class Click
{
    public Guid Id { get; set; }
    public Guid LinkId { get; set; }
    public DateTimeOffset Timestamp { get; set; } = DateTimeOffset.UtcNow;
    public string? Referrer { get; set; }
    public string? UserAgent { get; set; }
    public string? DeviceType { get; set; }
    public string AccessSource { get; set; } = "direct";

    public Link Link { get; set; } = null!;
}
