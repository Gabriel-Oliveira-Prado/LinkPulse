using LinkPulse.Server.Endpoints;
using LinkPulse.Server.Dtos;
using LinkPulse.Server.Interfaces;
using LinkPulse.Server.Models;
using LinkPulse.Server.Security;
using LinkPulse.Server.Services;
using Microsoft.AspNetCore.Mvc;
namespace LinkPulse.Server.Controllers;
[ApiController]
public sealed class RedirecionamentosController : ControllerBase
{
    private readonly GerenciadorLinks _GerenciadorLinks;
    private readonly IClique _CliqueRepositorio;
    private readonly LinkCache _Cache;
    private readonly FilaCliques _FilaCliques;
    private readonly IConfiguration _Configuracao;
    private readonly TimeProvider _Relogio;
    public RedirecionamentosController(
        GerenciadorLinks gerenciadorLinks,
        IClique cliqueRepositorio,
        LinkCache cache,
        FilaCliques filaCliques,
        IConfiguration configuracao,
        TimeProvider relogio)
    {
        _GerenciadorLinks = gerenciadorLinks;
        _CliqueRepositorio = cliqueRepositorio;
        _Cache = cache;
        _FilaCliques = filaCliques;
        _Configuracao = configuracao;
        _Relogio = relogio;
    }
    [HttpGet("/r/{codigo}")]
    public async Task<IActionResult> Redirecionar(string codigo,CancellationToken cancellationToken)
    {
        var linkEmCache = await _Cache.Obter(codigo);
        Guid idLink;
        string urlOriginal;

        if (linkEmCache is not null)
        {
            bool expirado = linkEmCache.ExpiraEm is { } expiraEm &&
                            expiraEm <= _Relogio.GetUtcNow();
            if (!linkEmCache.Ativo || expirado)
            {
                await _Cache.Remover(codigo);
                return PaginaHtmlNaoEncontrada(PaginasErro.LinkExpiradoOuInativo(codigo));
            }

            idLink = linkEmCache.Id;
            urlOriginal = linkEmCache.UrlOriginal;
        }
        else
        {
            var link = await _GerenciadorLinks.ConsultarRedirecionamento(
                new ConsultaRedirecionamentoDTO(codigo, dominio: null),
                cancellationToken);

            if (link is null)
                return PaginaHtmlNaoEncontrada(PaginasErro.LinkNaoEncontrado(codigo));

            bool expirado = link.ExpiraEm is { } expiraEm &&
                            expiraEm <= _Relogio.GetUtcNow();
            if (!link.Ativo || expirado)
                return PaginaHtmlNaoEncontrada(PaginasErro.LinkExpiradoOuInativo(codigo));

            idLink = link.Id;
            urlOriginal = link.UrlOriginal;
            await _Cache.Salvar(codigo, link);
        }

        await RegistrarAnalytics(idLink, cancellationToken);
        return Redirect(urlOriginal);
    }

    [HttpGet("/{codigo:regex(^[[a-zA-Z0-9_-]]+$):minlength(3):maxlength(20)}")]
    public async Task<IActionResult> RedirecionarDominioPersonalizado(string codigo,CancellationToken cancellationToken)
    {
        string host = Request.Host.Host.TrimEnd('.').ToLowerInvariant();
        string[] dominiosPermitidos = _Configuracao
            .GetSection("CustomDomains:Allowed")
            .Get<string[]>() ?? Array.Empty<string>();
        bool hostPermitido = dominiosPermitidos.Any(dominio =>
            string.Equals(dominio.Trim().TrimEnd('.'), host, StringComparison.OrdinalIgnoreCase));
        if (!hostPermitido)
            return NotFound();

        var link = await _GerenciadorLinks.ConsultarRedirecionamento(
            new ConsultaRedirecionamentoDTO(codigo, host),
            cancellationToken);
        bool expirado = link?.ExpiraEm is { } expiraEm &&
                        expiraEm <= _Relogio.GetUtcNow();
        if (link is null || !link.Ativo || expirado)
            return PaginaHtmlNaoEncontrada(PaginasErro.LinkNaoEncontrado(codigo));

        await RegistrarAnalytics(link.Id, cancellationToken);
        return Redirect(link.UrlOriginal);
    }

    private async Task RegistrarAnalytics(Guid idLink,CancellationToken cancellationToken)
    {
        if (!ConfiguracaoPrivacidade.AnalyticsAtivo(_Configuracao))
            return;

        bool respeitarSinaisPrivacidade = ConfiguracaoPrivacidade.RespeitarSinais(_Configuracao);
        if (!PrivacidadeAnalytics.DeveRegistrar(Request.Headers, respeitarSinaisPrivacidade))
            return;

        string agenteUsuario = Request.Headers.UserAgent.ToString();
        await _FilaCliques.Enfileirar(_CliqueRepositorio, new CliquePendente
        {
            Id = Guid.NewGuid(),
            IdLink = idLink,
            RegistradoEm = _Relogio.GetUtcNow(),
            Referenciador = PrivacidadeAnalytics.MinimizarReferenciador(Request.Headers.Referer.ToString()),
            TipoDispositivo = DetectorDispositivo.DetectarTipo(agenteUsuario),
            OrigemAcesso = string.Equals(
                Request.Query["source"].ToString(),
                "qr",
                StringComparison.OrdinalIgnoreCase)
                ? "qr"
                : "direct"
        }, cancellationToken);
    }
    private static ContentResult PaginaHtmlNaoEncontrada(string conteudo) => new()
    {
        Content = conteudo,
        ContentType = "text/html; charset=utf-8",
        StatusCode = StatusCodes.Status404NotFound
    };
}