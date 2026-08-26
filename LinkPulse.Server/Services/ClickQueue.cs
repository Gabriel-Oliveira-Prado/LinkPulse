using LinkPulse.Server.Data;
using LinkPulse.Server.Models;
using Microsoft.EntityFrameworkCore;
using System.Threading.Channels;

namespace LinkPulse.Server.Services;

public sealed class ClickQueue(ILogger<ClickQueue> logger)
{
    private const int Capacity = 10_000;
    private readonly Channel<Click> _channel = Channel.CreateBounded<Click>(new BoundedChannelOptions(Capacity)
    {
        SingleReader = true,
        SingleWriter = false,
        FullMode = BoundedChannelFullMode.Wait
    });
    private long _droppedClicks;

    internal ChannelReader<Click> Reader => _channel.Reader;

    public bool TryEnqueue(Click click)
    {
        if (_channel.Writer.TryWrite(click))
            return true;

        long droppedClicks = Interlocked.Increment(ref _droppedClicks);
        if (droppedClicks == 1 || droppedClicks % 100 == 0)
        {
            logger.LogWarning(
                "Fila de cliques cheia. {DroppedClicks} clique(s) descartado(s) para proteger a memória do processo.",
                droppedClicks);
        }

        return false;
    }

    public void Complete() => _channel.Writer.TryComplete();
}

public sealed class ClickProcessorBackgroundService(
    ClickQueue queue,
    IServiceScopeFactory scopeFactory,
    ILogger<ClickProcessorBackgroundService> logger) : BackgroundService
{
    private const int BatchSize = 100;

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        try
        {
            while (await queue.Reader.WaitToReadAsync())
            {
                var batch = new List<Click>(BatchSize);
                while (batch.Count < BatchSize && queue.Reader.TryRead(out var click))
                    batch.Add(click);

                if (batch.Count > 0)
                    await PersistBatchAsync(batch);
            }
        }
        catch (Exception exception)
        {
            logger.LogCritical(exception, "O processador da fila de cliques foi interrompido inesperadamente.");
            throw;
        }
    }

    public override async Task StopAsync(CancellationToken cancellationToken)
    {
        queue.Complete();
        await base.StopAsync(cancellationToken);
    }

    private async Task PersistBatchAsync(IReadOnlyCollection<Click> batch)
    {
        try
        {
            await using var scope = scopeFactory.CreateAsyncScope();
            var dbContext = scope.ServiceProvider.GetRequiredService<LinkPulseDbContext>();
            dbContext.Clicks.AddRange(batch);
            await dbContext.SaveChangesAsync();
        }
        catch (DbUpdateException exception)
        {
            logger.LogError(
                exception,
                "Erro ao persistir um lote de {ClickCount} clique(s). O lote foi descartado.",
                batch.Count);
        }
    }
}
