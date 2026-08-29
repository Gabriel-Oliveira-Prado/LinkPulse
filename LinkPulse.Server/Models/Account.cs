namespace LinkPulse.Server.Models;

public sealed class Account
{
    public Guid Id { get; set; }
    public required string OwnerId { get; set; }
    public required string Username { get; set; }
    public required string NormalizedUsername { get; set; }
    public required string PasswordHash { get; set; }
    public required string RecoveryCodeHash { get; set; }
    public required string SecurityStamp { get; set; }
    public int FailedLoginAttempts { get; set; }
    public DateTimeOffset? LockoutEnd { get; set; }
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
}
