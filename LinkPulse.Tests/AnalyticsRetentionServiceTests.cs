using LinkPulse.Server.Data;
using LinkPulse.Server.Models;
using LinkPulse.Server.Services;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace LinkPulse.Tests;

public sealed class AnalyticsRetentionServiceTests
{
    [Fact(DisplayName = "Retenção deve apagar dados antigos de visitante e preservar os de conta")]
    public async Task Cleanup_RemovesOnlyExpiredGuestAnalytics()
    {
        await using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();
        var options = new DbContextOptionsBuilder<LinkPulseDbContext>()
            .UseSqlite(connection)
            .Options;
        await using var db = new LinkPulseDbContext(options);
        await db.Database.EnsureCreatedAsync();

        string guestOwnerId = $"guest-{Guid.NewGuid():N}";
        string accountOwnerId = $"account-{Guid.NewGuid():N}";
        var guestLink = CreateLink(guestOwnerId, $"g{Guid.NewGuid():N}"[..12]);
        var accountLink = CreateLink(accountOwnerId, $"a{Guid.NewGuid():N}"[..12]);
        db.Accounts.Add(new Account
        {
            Id = Guid.NewGuid(),
            OwnerId = accountOwnerId,
            Username = "retention-user",
            NormalizedUsername = "RETENTION-USER",
            PasswordHash = "not-used-in-this-test",
            RecoveryCodeHash = "not-used-in-this-test",
            SecurityStamp = Guid.NewGuid().ToString("N")
        });
        db.Links.AddRange(guestLink, accountLink);

        var oldGuestClick = CreateClick(guestLink.Id, DateTimeOffset.UtcNow.AddDays(-181));
        var recentGuestClick = CreateClick(guestLink.Id, DateTimeOffset.UtcNow.AddDays(-10));
        var oldAccountClick = CreateClick(accountLink.Id, DateTimeOffset.UtcNow.AddDays(-500));
        var oldGuestPending = CreatePendingClick(guestLink.Id, DateTimeOffset.UtcNow.AddDays(-181));
        var oldAccountPending = CreatePendingClick(accountLink.Id, DateTimeOffset.UtcNow.AddDays(-500));
        db.Clicks.AddRange(oldGuestClick, recentGuestClick, oldAccountClick);
        db.PendingClicks.AddRange(oldGuestPending, oldAccountPending);
        await db.SaveChangesAsync();

        var result = await AnalyticsRetentionService.DeleteExpiredGuestAnalyticsAsync(db, 180);

        Assert.Equal(1, result.ClicksDeleted);
        Assert.Equal(1, result.PendingDeleted);
        Assert.False(await db.Clicks.AnyAsync(click => click.Id == oldGuestClick.Id));
        Assert.True(await db.Clicks.AnyAsync(click => click.Id == recentGuestClick.Id));
        Assert.True(await db.Clicks.AnyAsync(click => click.Id == oldAccountClick.Id));
        Assert.False(await db.PendingClicks.AnyAsync(click => click.Id == oldGuestPending.Id));
        Assert.True(await db.PendingClicks.AnyAsync(click => click.Id == oldAccountPending.Id));
    }

    private static Link CreateLink(string ownerId, string slug) => new()
    {
        Id = Guid.NewGuid(),
        OwnerId = ownerId,
        Slug = slug,
        OriginalUrl = "https://example.com",
        CreatedAt = DateTimeOffset.UtcNow.AddDays(-600)
    };

    private static Click CreateClick(Guid linkId, DateTimeOffset timestamp) => new()
    {
        Id = Guid.NewGuid(),
        LinkId = linkId,
        Timestamp = timestamp,
        DeviceType = "Desktop"
    };

    private static PendingClick CreatePendingClick(Guid linkId, DateTimeOffset timestamp) => new()
    {
        Id = Guid.NewGuid(),
        LinkId = linkId,
        Timestamp = timestamp,
        DeviceType = "Desktop"
    };
}
