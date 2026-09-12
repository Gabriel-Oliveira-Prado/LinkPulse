using LinkPulse.Server.Models;
using LinkPulse.Server.Interfaces;
using System.Data.Common;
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

    public async Task Enfileirar(
        IClique repositorio,
        CliquePendente clique,
        CancellationToken cancellationToken)
    {
        try
        {
            await repositorio.SalvarPendente(clique, cancellationToken);
            Sinalizar();
        }
        catch (Exception exception) when (exception is DbException or OperationCanceledException)
        {
            logger.LogError(exception, "Não foi possível persistir o clique {IdClique} na caixa de saída.", clique.Id);
        }
    }

    public bool Sinalizar() => _signal.Writer.TryWrite(0);

    public void Concluir() => _signal.Writer.TryComplete();
}

public sealed class ProcessadorCliques(
    FilaCliques fila,
    IServiceScopeFactory scopeFactory,
    ILogger<ProcessadorCliques> logger) : BackgroundService
{
    private const int TamanhoLote = 100;
    private static readonly TimeSpan IntervaloConsulta = TimeSpan.FromSeconds(5);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                while (await PersistirProximoLote(stoppingToken))
                {
                }

                using var timeout = CancellationTokenSource.CreateLinkedTokenSource(stoppingToken);
                timeout.CancelAfter(IntervaloConsulta);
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
                catch (ChannelClosedException)
                {
                    break;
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

    private async Task<bool> PersistirProximoLote(CancellationToken cancellationToken)
    {
        await using var scope = scopeFactory.CreateAsyncScope();
        var repositorio = scope.ServiceProvider.GetRequiredService<IClique>();
        int processados = await repositorio.ProcessarPendentes(TamanhoLote, cancellationToken);
        return processados == TamanhoLote;
    }
}
