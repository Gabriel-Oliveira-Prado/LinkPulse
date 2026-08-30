using LinkPulse.Server.Security;

namespace LinkPulse.Server.Endpoints;

public static class PrivacidadeEndpoints
{
    public static IEndpointRouteBuilder MapPrivacidadeEndpoints(this IEndpointRouteBuilder rotas)
    {
        rotas.MapGet("/api/v1/privacidade", (IConfiguration configuracao) => Results.Ok(new
        {
            nomeControlador = ConfiguracaoPrivacidade.LerTexto(
                configuracao,
                "NomeControlador",
                "ControllerName",
                "Gabriel Oliveira"),
            urlContato = ConfiguracaoPrivacidade.LerTexto(
                configuracao,
                "UrlContato",
                "ContactUrl",
                "https://github.com/Gabriel-Oliveira-Prado"),
            versaoPolitica = ConfiguracaoPrivacidade.LerTexto(
                configuracao,
                "VersaoPolitica",
                "PolicyVersion",
                "2026-08-28"),
            contaOpcional = true,
            analyticsAtivo = ConfiguracaoPrivacidade.AnalyticsAtivo(configuracao),
            diasRetencaoAnalytics = ConfiguracaoPrivacidade.DiasRetencaoAnalytics(configuracao),
            diasRetencaoAnalyticsVisitante = ConfiguracaoPrivacidade.DiasRetencaoAnalytics(configuracao),
            retencaoAnalyticsConta = "Sem expiração automática enquanto o link e a conta existirem.",
            sinaisPrivacidadeRespeitados = ConfiguracaoPrivacidade.RespeitarSinais(configuracao),
            finalidadeAnalytics = "Exibir contagem de acessos, origem resumida, canal QR/link e categoria de dispositivo ao dono do link.",
            dadosAnalyticsArmazenados = new[] { "horário", "origem do referenciador", "canal de acesso (QR ou link)", "categoria de dispositivo" },
            dadosAnalyticsNaoArmazenados = new[] { "endereço IP", "User-Agent completo", "caminho ou query do referenciador" },
            controles = new[]
            {
                "Exportação CSV dos links e totais de acesso",
                "Exclusão individual ou total de links",
                "Exclusão permanente da conta e dos analytics"
            }
        }))
        .WithName("v1_ObterInformacoesPrivacidade")
        .WithSummary("Informa as práticas técnicas de privacidade do serviço");

        return rotas;
    }
}
