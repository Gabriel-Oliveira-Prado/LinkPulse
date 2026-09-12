using LinkPulse.Server.Dtos;
using StackExchange.Redis;
using System.Text.Json;

namespace LinkPulse.Server.Services;

public sealed class LinkCache(
    ILogger<LinkCache> logger,
    TimeProvider relogio,
    IConnectionMultiplexer? redis = null)
{
    private const string ChaveVersao = "linkpulse:cache:versao";
    private const string PrefixoChave = "linkpulse:slug";

    public async Task<DadosRedirecionamentoDTO?> Obter(string codigo)
    {
        if (redis is null)
            return null;

        try
        {
            var bancoRedis = redis.GetDatabase();
            long versao = await ObterVersao(bancoRedis);
            var valor = await bancoRedis.StringGetAsync(MontarChave(versao, codigo));
            return valor.HasValue
                ? JsonSerializer.Deserialize<DadosRedirecionamentoDTO>(valor.ToString())
                : null;
        }
        catch (Exception exception)
        {
            logger.LogWarning(exception, "Falha ao ler o código {Codigo} do Redis; usando o banco de dados.", codigo);
            return null;
        }
    }

    public async Task Salvar(string codigo, DadosRedirecionamentoDTO link)
    {
        if (redis is null)
            return;

        try
        {
            var bancoRedis = redis.GetDatabase();
            long versao = await ObterVersao(bancoRedis);
            TimeSpan validade = TimeSpan.FromHours(24);
            if (link.ExpiraEm is { } expiraEm)
            {
                var tempoRestante = expiraEm - relogio.GetUtcNow();
                if (tempoRestante <= TimeSpan.Zero)
                    return;

                if (tempoRestante < validade)
                    validade = tempoRestante;
            }

            await bancoRedis.StringSetAsync(
                MontarChave(versao, codigo),
                JsonSerializer.Serialize(link),
                validade);
        }
        catch (Exception exception)
        {
            logger.LogWarning(exception, "Falha ao armazenar o código {Codigo} no Redis.", codigo);
        }
    }

    public async Task Remover(string codigo)
    {
        if (redis is null)
            return;

        try
        {
            var bancoRedis = redis.GetDatabase();
            long versao = await ObterVersao(bancoRedis);
            await bancoRedis.KeyDeleteAsync(MontarChave(versao, codigo));
        }
        catch (Exception exception)
        {
            logger.LogWarning(exception, "Falha ao invalidar o código {Codigo} no Redis.", codigo);
        }
    }

    public async Task Limpar()
    {
        if (redis is null)
            return;

        try
        {
            await redis.GetDatabase().StringIncrementAsync(ChaveVersao);
        }
        catch (Exception exception)
        {
            logger.LogWarning(exception, "Falha ao limpar as chaves de links no Redis.");
        }
    }

    private static async Task<long> ObterVersao(IDatabase bancoRedis)
    {
        var valor = await bancoRedis.StringGetAsync(ChaveVersao);
        return long.TryParse(valor.ToString(), out long versao) ? versao : 0;
    }

    private static RedisKey MontarChave(long versao, string codigo) =>
        $"{PrefixoChave}:{versao}:{codigo}";
}
