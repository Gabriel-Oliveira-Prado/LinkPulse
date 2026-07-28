using LinkPulse.Server.Data;
using LinkPulse.Server.Models;
using System.Threading.Channels;

namespace LinkPulse.Server.Services;

// Fila em memória não bloqueante para registro assíncrono de cliques
public class ClickQueue
{
    private readonly Channel<Click> _channel = Channel.CreateUnbounded<Click>(new UnboundedChannelOptions
    {
        SingleReader = true
    });

    public ValueTask EnqueueAsync(Click click, CancellationToken cancellationToken = default)
    {
        return _channel.Writer.WriteAsync(click, cancellationToken);
    }

    public ValueTask<Click> DequeueAsync(CancellationToken cancellationToken)
    {
        return _channel.Reader.ReadAsync(cancellationToken);
    }
}

// Serviço de segundo plano para persistência de cliques no banco SQLite
public class ClickProcessorBackgroundService : BackgroundService
{
    private readonly ClickQueue _queue;
    private readonly IServiceProvider _serviceProvider;
    private readonly ILogger<ClickProcessorBackgroundService> _logger;

    public ClickProcessorBackgroundService(
        ClickQueue queue,
        IServiceProvider serviceProvider,
        ILogger<ClickProcessorBackgroundService> logger)
    {
        _queue = queue;
        _serviceProvider = serviceProvider;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                var click = await _queue.DequeueAsync(stoppingToken);
                using var scope = _serviceProvider.CreateScope();
                var dbContext = scope.ServiceProvider.GetRequiredService<LinkPulseDbContext>();
                dbContext.Clicks.Add(click);
                await dbContext.SaveChangesAsync(stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erro ao processar clique em segundo plano.");
            }
        }
    }
}