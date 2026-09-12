using LinkPulse.Server.Security;
using LinkPulse.Server.Domain;
using LinkPulse.Server.Dtos;
using Microsoft.AspNetCore.Mvc;

namespace LinkPulse.Server.Controllers;

[ApiController]
[Route("api/v1/privacidade")]
public sealed class PrivacidadeController(IConfiguration configuracao) : ControllerBase
{
    [HttpGet]
    public ActionResult<InformacoesPrivacidadeDTO> ObterInformacoes()
    {
        string nomeControlador = ConfiguracaoPrivacidade.LerTexto(
            configuracao,
            "NomeControlador",
            "ControllerName",
            "Gabriel Oliveira");
        string urlContato = ConfiguracaoPrivacidade.LerTexto(
            configuracao,
            "UrlContato",
            "ContactUrl",
            "https://github.com/Gabriel-Oliveira-Prado");
        string versaoPolitica = ConfiguracaoPrivacidade.LerTexto(
            configuracao,
            "VersaoPolitica",
            "PolicyVersion",
            "2026-08-28");
        int diasRetencao = ConfiguracaoPrivacidade.DiasRetencaoAnalytics(configuracao);

        var informacoes = new InformacoesPrivacidadeDTO(
            nomeControlador,
            urlContato,
            versaoPolitica,
            contaOpcional: true,
            LimitesUso.LinksVisitante,
            ConfiguracaoPrivacidade.AnalyticsAtivo(configuracao),
            diasRetencao,
            diasRetencao,
            "Sem expiração automática enquanto o link e a conta existirem.",
            ConfiguracaoPrivacidade.RespeitarSinais(configuracao),
            "Exibir ao proprietário visitante ou cadastrado a contagem de acessos, origem resumida, canal QR/link e categoria de dispositivo.",
            [
                "horário",
                "origem do referenciador",
                "canal de acesso (QR ou link)",
                "categoria de dispositivo"
            ],
            [
                "endereço IP",
                "User-Agent completo",
                "caminho ou query do referenciador"
            ],
            [
                "Exportação CSV dos links e totais de acesso",
                "Exclusão individual ou total de links",
                "Exclusão permanente da conta e dos analytics"
            ]);

        return Ok(informacoes);
    }
}