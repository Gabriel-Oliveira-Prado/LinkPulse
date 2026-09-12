using LinkPulse.Server.Dtos;
using LinkPulse.Server.Interfaces;
using LinkPulse.Server.Security;

namespace LinkPulse.Server.Services;

public sealed class LimpadorAnalytics(
    IServiceScopeFactory scopeFactory,
    IConfiguration configuration,
    TimeProvider relogio,
    ILogger<LimpadorAnalytics> logger) : BackgroundService
{
    private static readonly TimeSpan IntervaloLimpeza = TimeSpan.FromHours(24);
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        int diasRetencao = ConfiguracaoPrivacidade.DiasRetencaoAnalytics(configuration);
        await ExcluirAnalyticsExpirados(diasRetencao, stoppingToken);
        using var timer = new PeriodicTimer(IntervaloLimpeza);
        while (await timer.WaitForNextTickAsync(stoppingToken))
            await ExcluirAnalyticsExpirados(diasRetencao, stoppingToken);
    }
    private async Task ExcluirAnalyticsExpirados(int diasRetencao, CancellationToken cancellationToken)
    {
        await using var scope = scopeFactory.CreateAsyncScope();
        var repositorio = scope.ServiceProvider.GetRequiredService<IClique>();
        var resultado = await ExcluirAnalyticsExpiradosDeVisitantes(
            repositorio,
            diasRetencao,
            relogio,
            cancellationToken);

        if (resultado.PendentesExcluidos > 0 || resultado.CliquesExcluidos > 0)
        {
            logger.LogInformation(
                "Retenção de visitantes removeu {ClicksDeleted} cliques e {PendingDeleted} eventos pendentes expirados.",
                resultado.CliquesExcluidos,
                resultado.PendentesExcluidos);
        }
    }
    public static async Task<ResultadoLimpezaAnalyticsDTO> ExcluirAnalyticsExpiradosDeVisitantes(
        IClique repositorio,
        int diasRetencao,
        TimeProvider relogio,
        CancellationToken cancellationToken = default)
    {
        diasRetencao = ConfiguracaoPrivacidade.LimitarDiasRetencaoVisitante(diasRetencao);
        DateTimeOffset limite = relogio.GetUtcNow().AddDays(-diasRetencao);
        return await repositorio.ExcluirAnalyticsExpiradosDeVisitantes(limite, cancellationToken);
    }
}
