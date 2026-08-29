using LinkPulse.Server.Data;
using LinkPulse.Server.Models;
using Microsoft.EntityFrameworkCore;
using System.Threading.Channels;

namespace LinkPulse.Server.Services;

/// <summary>
/// Persiste eventos antes de sinalizar o processador. O canal é apenas um aviso;
/// a fonte de verdade é a tabela PendingClicks.
/// </summary>
public sealed class ClickQueue(ILogger<ClickQueue> logger)
{
    private readonly Channel<byte> _signal = Channel.CreateBounded<byte>(new BoundedChannelOptions(1)
    {
        SingleReader = true,
        SingleWriter = false,
        FullMode = BoundedChannelFullMode.Wait
    });

    internal ChannelReader<byte> Reader => _signal.Reader;

    public async Task<bool> EnqueueAsync(
        LinkPulseDbContext db,
        PendingClick click,
        CancellationToken cancellationToken)
    {
        try
        {
            db.PendingClicks.Add(click);
            await db.SaveChangesAsync(cancellationToken);
            Signal();
            return true;
        }
        catch (Exception exception) when (exception is DbUpdateException or OperationCanceledException)
        {
            logger.LogError(exception, "Não foi possível persistir o clique {ClickId} na caixa de saída.", click.Id);
            return false;
        }
    }

    public bool Signal() => _signal.Writer.TryWrite(0);

    public void Complete() => _signal.Writer.TryComplete();
}

public sealed class ClickProcessorBackgroundService(
    ClickQueue queue,
    IServiceScopeFactory scopeFactory,
    ILogger<ClickProcessorBackgroundService> logger) : BackgroundService
{
    private const int BatchSize = 100;
    private static readonly TimeSpan PollInterval = TimeSpan.FromSeconds(5);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                while (await PersistNextBatchAsync(stoppingToken))
                {
                }

                using var timeout = CancellationTokenSource.CreateLinkedTokenSource(stoppingToken);
                timeout.CancelAfter(PollInterval);
                try
                {
                    await queue.Reader.ReadAsync(timeout.Token);
                    while (queue.Reader.TryRead(out _))
                    {
                    }
                }
                catch (OperationCanceledException) when (!stoppingToken.IsCancellationRequested)
                {
                    // A consulta periódica recupera eventos após reinícios e falhas transitórias.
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
        queue.Complete();
        await base.StopAsync(cancellationToken);
    }

    private async Task<bool> PersistNextBatchAsync(CancellationToken cancellationToken)
    {
        await using var scope = scopeFactory.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<LinkPulseDbContext>();
        var pending = await db.PendingClicks
            .OrderBy(click => click.Timestamp)
            .Take(BatchSize)
            .ToListAsync(cancellationToken);

        if (pending.Count == 0)
            return false;

        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        db.Clicks.AddRange(pending.Select(click => new Click
        {
            Id = click.Id,
            LinkId = click.LinkId,
            Timestamp = click.Timestamp,
            Referrer = click.Referrer,
            UserAgent = click.UserAgent,
            DeviceType = click.DeviceType,
            AccessSource = click.AccessSource
        }));
        db.PendingClicks.RemoveRange(pending);
        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return pending.Count == BatchSize;
    }
}
