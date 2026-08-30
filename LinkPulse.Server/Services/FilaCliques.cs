using LinkPulse.Server.Data;
using LinkPulse.Server.Models;
using Microsoft.EntityFrameworkCore;
using System.Threading.Channels;

namespace LinkPulse.Server.Services;

/* CliquesPendentes é a fonte durável; o canal apenas sinaliza o processador. */
public sealed class FilaCliques(ILogger<FilaCliques> logger)
{
    private readonly Channel<byte> _signal = Channel.CreateBounded<byte>(new BoundedChannelOptions(1)
    {
        SingleReader = true,
        SingleWriter = false,
        FullMode = BoundedChannelFullMode.Wait
    });

    internal ChannelReader<byte> Leitor => _signal.Reader;

    public async Task<bool> EnfileirarAsync(
        LinkPulseDbContext db,
        CliquePendente click,
        CancellationToken cancellationToken)
    {
        try
        {
            db.CliquesPendentes.Add(click);
            await db.SaveChangesAsync(cancellationToken);
            Sinalizar();
            return true;
        }
        catch (Exception exception) when (exception is DbUpdateException or OperationCanceledException)
        {
            logger.LogError(exception, "Não foi possível persistir o clique {IdClique} na caixa de saída.", click.Id);
            return false;
        }
    }

    public bool Sinalizar() => _signal.Writer.TryWrite(0);

    public void Concluir() => _signal.Writer.TryComplete();
}

public sealed class ProcessadorCliquesBackgroundService(
    FilaCliques fila,
    IServiceScopeFactory scopeFactory,
    ILogger<ProcessadorCliquesBackgroundService> logger) : BackgroundService
{
    private const int BatchSize = 100;
    private static readonly TimeSpan PollInterval = TimeSpan.FromSeconds(5);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                while (await PersistirProximoLoteAsync(stoppingToken))
                {
                }

                using var timeout = CancellationTokenSource.CreateLinkedTokenSource(stoppingToken);
                timeout.CancelAfter(PollInterval);
                try
                {
                    await fila.Leitor.ReadAsync(timeout.Token);
                    while (fila.Leitor.TryRead(out _))
                    {
                    }
                }
                catch (OperationCanceledException) when (!stoppingToken.IsCancellationRequested)
                {
                    /* O polling recupera eventos após reinícios e falhas transitórias. */
                }
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception exception)
            {
                logger.LogError(exception, "Falha transitória ao processar a caixa de saída de cliques.");
                await Task.Delay(TimeSpan.FromSeconds(2), stoppingToken);
            }
        }
    }

    public override async Task StopAsync(CancellationToken cancellationToken)
    {
        fila.Concluir();
        await base.StopAsync(cancellationToken);
    }

    private async Task<bool> PersistirProximoLoteAsync(CancellationToken cancellationToken)
    {
        await using var scope = scopeFactory.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<LinkPulseDbContext>();
        var pending = await db.CliquesPendentes
            .OrderBy(click => click.RegistradoEm)
            .Take(BatchSize)
            .ToListAsync(cancellationToken);

        if (pending.Count == 0)
            return false;

        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        db.Cliques.AddRange(pending.Select(click => new Clique
        {
            Id = click.Id,
            IdLink = click.IdLink,
            RegistradoEm = click.RegistradoEm,
            Referenciador = click.Referenciador,
            TipoDispositivo = click.TipoDispositivo,
            OrigemAcesso = click.OrigemAcesso
        }));
        db.CliquesPendentes.RemoveRange(pending);
        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return pending.Count == BatchSize;
    }
}
