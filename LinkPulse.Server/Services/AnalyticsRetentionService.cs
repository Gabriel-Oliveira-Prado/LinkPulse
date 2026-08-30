using LinkPulse.Server.Data;
using LinkPulse.Server.Security;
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
        int retentionDays = ConfiguracaoPrivacidade.DiasRetencaoAnalytics(configuration);
        if (retentionDays is < 1 or > 3650)
        {
            throw new InvalidOperationException(
                "Privacidade:DiasRetencaoAnalytics deve estar entre 1 e 3650 dias.");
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

        if (result.PendentesExcluidos > 0 || result.CliquesExcluidos > 0)
        {
            logger.LogInformation(
                "Retenção de visitantes removeu {ClicksDeleted} cliques e {PendingDeleted} eventos pendentes expirados.",
                result.CliquesExcluidos,
                result.PendentesExcluidos);
        }
    }

    public static async Task<AnalyticsCleanupResult> DeleteExpiredGuestAnalyticsAsync(
        LinkPulseDbContext db,
        int retentionDays,
        CancellationToken cancellationToken = default)
    {
        DateTimeOffset cutoff = DateTimeOffset.UtcNow.AddDays(-retentionDays);

        int pendingDeleted = await db.CliquesPendentes
            .Where(click => click.RegistradoEm < cutoff && click.LinkEncurtado.IdUsuario == null)
            .ExecuteDeleteAsync(cancellationToken);
        int clicksDeleted = await db.Cliques
            .Where(click => click.RegistradoEm < cutoff && click.LinkEncurtado.IdUsuario == null)
            .ExecuteDeleteAsync(cancellationToken);

        return new AnalyticsCleanupResult(clicksDeleted, pendingDeleted);
    }
}

public readonly record struct AnalyticsCleanupResult(int CliquesExcluidos, int PendentesExcluidos);
