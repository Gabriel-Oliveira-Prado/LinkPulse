using LinkPulse.Server.Data;
using Microsoft.EntityFrameworkCore;

namespace LinkPulse.Server.Services;

public sealed class AnalyticsRetentionService(
    IServiceScopeFactory scopeFactory,
    IConfiguration configuration,
    ILogger<AnalyticsRetentionService> logger) : BackgroundService
{
    private static readonly TimeSpan CleanupInterval = TimeSpan.FromHours(24);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        int retentionDays = configuration.GetValue<int?>("Privacy:AnalyticsRetentionDays") ?? 180;
        if (retentionDays is < 1 or > 3650)
        {
            throw new InvalidOperationException(
                "Privacy:AnalyticsRetentionDays deve estar entre 1 e 3650 dias.");
        }

        await DeleteExpiredAnalyticsAsync(retentionDays, stoppingToken);
        using var timer = new PeriodicTimer(CleanupInterval);
        while (await timer.WaitForNextTickAsync(stoppingToken))
            await DeleteExpiredAnalyticsAsync(retentionDays, stoppingToken);
    }

    private async Task DeleteExpiredAnalyticsAsync(int retentionDays, CancellationToken cancellationToken)
    {
        await using var scope = scopeFactory.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<LinkPulseDbContext>();
        var result = await DeleteExpiredGuestAnalyticsAsync(db, retentionDays, cancellationToken);

        if (result.PendingDeleted > 0 || result.ClicksDeleted > 0)
        {
            logger.LogInformation(
                "Retenção de visitantes removeu {ClicksDeleted} cliques e {PendingDeleted} eventos pendentes expirados.",
                result.ClicksDeleted,
                result.PendingDeleted);
        }
    }

    public static async Task<AnalyticsCleanupResult> DeleteExpiredGuestAnalyticsAsync(
        LinkPulseDbContext db,
        int retentionDays,
        CancellationToken cancellationToken = default)
    {
        DateTimeOffset cutoff = DateTimeOffset.UtcNow.AddDays(-retentionDays);
        var accountOwnerIds = db.Accounts
            .AsNoTracking()
            .Select(account => account.OwnerId);

        int pendingDeleted = await db.PendingClicks
            .Where(click => click.Timestamp < cutoff &&
                !accountOwnerIds.Contains(click.Link.OwnerId))
            .ExecuteDeleteAsync(cancellationToken);
        int clicksDeleted = await db.Clicks
            .Where(click => click.Timestamp < cutoff &&
                !accountOwnerIds.Contains(click.Link.OwnerId))
            .ExecuteDeleteAsync(cancellationToken);

        return new AnalyticsCleanupResult(clicksDeleted, pendingDeleted);
    }
}

public readonly record struct AnalyticsCleanupResult(int ClicksDeleted, int PendingDeleted);
