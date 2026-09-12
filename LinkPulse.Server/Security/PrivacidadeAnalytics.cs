using Microsoft.AspNetCore.Http;

namespace LinkPulse.Server.Security;

public static class PrivacidadeAnalytics
{
    public static bool DeveRegistrar(IHeaderDictionary cabecalhos, bool respeitarSinaisPrivacidade = true)
    {
        if (!respeitarSinaisPrivacidade)
            return true;

        return !TemSinalAtivo(cabecalhos, "Sec-GPC") && !TemSinalAtivo(cabecalhos, "DNT");
    }

    /* Mantém somente a origem do referenciador, sem caminho, consulta ou credenciais. */
    public static string? MinimizarReferenciador(string valor)
    {
        if (!Uri.TryCreate(valor, UriKind.Absolute, out var uri) ||
            (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps) ||
            string.IsNullOrWhiteSpace(uri.IdnHost))
        {
            return null;
        }

        string host = uri.HostNameType == UriHostNameType.IPv6 ? $"[{uri.IdnHost}]" : uri.IdnHost;
        string porta = uri.IsDefaultPort ? string.Empty : $":{uri.Port}";
        return $"{uri.Scheme}://{host}{porta}";
    }

    private static bool TemSinalAtivo(IHeaderDictionary cabecalhos, string nomeCabecalho)
    {
        if (!cabecalhos.TryGetValue(nomeCabecalho, out var valores))
            return false;

        return valores.ToString()
            .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Any(valor => valor == "1");
    }
}

public static class ConfiguracaoPrivacidade
{
    public const int DiasMaximosRetencaoVisitante = 180;

    public static bool AnalyticsAtivo(IConfiguration configuracao) =>
        LerValor<bool>(configuracao, "AnalyticsAtivo", "AnalyticsEnabled") is not false;

    public static int DiasRetencaoAnalytics(IConfiguration configuracao) =>
        LimitarDiasRetencaoVisitante(
            LerValor<int>(configuracao, "DiasRetencaoAnalytics", "AnalyticsRetentionDays")
            ?? DiasMaximosRetencaoVisitante);

    public static int LimitarDiasRetencaoVisitante(int dias) =>
        Math.Clamp(dias, 1, DiasMaximosRetencaoVisitante);

    public static bool RespeitarSinais(IConfiguration configuracao) =>
        LerValor<bool>(configuracao, "RespeitarSinaisPrivacidade", "RespectPrivacySignals") is not false;

    public static string LerTexto(
        IConfiguration configuracao,
        string chave,
        string chaveLegada,
        string valorPadrao) =>
        configuracao[$"Privacidade:{chave}"] ?? configuracao[$"Privacy:{chaveLegada}"] ?? valorPadrao;

    private static T? LerValor<T>(
        IConfiguration configuracao,
        string chave,
        string chaveLegada) where T : struct =>
        configuracao.GetValue<T?>($"Privacidade:{chave}") ??
        configuracao.GetValue<T?>($"Privacy:{chaveLegada}");
}
