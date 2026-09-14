using FluentValidation;
using LinkPulse.Server.Dtos;
using LinkPulse.Server.Security;
using LinkPulse.Server.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
namespace LinkPulse.Server.Controllers;

[ApiController]
[Route("api/v1/links")]
[Authorize(Policy = DefinicoesSessaoAnonima.PoliticaAutorizacao)]
[EnableRateLimiting("ApiManagementPolicy")]
public sealed class LinksController : ControllerBase
{
    private readonly TimeProvider _Relogio;
    private readonly GerenciadorLinks _GerenciadorLinks;
    private readonly AnalisadorLinks _AnalisadorLinks;
    private readonly IValidator<CriarLinkDTO> _ValidadorCriacao;
    private readonly IValidator<AtualizarMetadadosLinkDTO> _ValidadorMetadados;

    public LinksController(
        GerenciadorLinks gerenciadorLinks,
        AnalisadorLinks analisadorLinks,
        TimeProvider relogio,
        IValidator<CriarLinkDTO> validadorCriacao,
        IValidator<AtualizarMetadadosLinkDTO> validadorMetadados)
    {
        _GerenciadorLinks = gerenciadorLinks;
        _AnalisadorLinks = analisadorLinks;
        _Relogio = relogio;
        _ValidadorCriacao = validadorCriacao;
        _ValidadorMetadados = validadorMetadados;
    }

    [HttpPost]
    [EnableRateLimiting("LinkCreationPolicy")]
    public async Task<IActionResult> Criar(
        CriarLinkDTO requisicao,
        CancellationToken cancellationToken)
    {
        var validacao = await _ValidadorCriacao.ValidateAsync(requisicao, cancellationToken);
        if (!validacao.IsValid)
            return ValidationProblem(new ValidationProblemDetails(validacao.ToDictionary()));

        var link = await _GerenciadorLinks.Criar(
            requisicao,
            DefinicoesSessaoAnonima.ObterIdProprietario(User),
            DefinicoesSessaoAnonima.ObterIdConta(User),
            cancellationToken);
        return Created("/api/v1/links", link);
    }

    [HttpGet]
    public async Task<ActionResult<ResultadoPaginadoDTO<LinkEncurtadoDTO>>> Listar(
        int pagina = 1,
        int tamanhoPagina = 10,
        string? busca = null,
        string? pasta = null,
        string? etiqueta = null,
        string? status = null,
        DateOnly? criadoEm = null)
    {
        CancellationToken cancellationToken = HttpContext.RequestAborted;
        pagina = Math.Max(1, pagina);
        tamanhoPagina = Math.Clamp(tamanhoPagina, 1, 50);

        DateTimeOffset agora = _Relogio.GetUtcNow();
        DateTimeOffset? criadoInicio = null;
        DateTimeOffset? criadoFim = null;
        if (criadoEm is { } dataCriacao)
        {
            if (dataCriacao == DateOnly.MaxValue)
                return Problem(
                    statusCode: StatusCodes.Status400BadRequest,
                    title: "Data de criação inválida",
                    detail: "Informe uma data anterior a 9999-12-31.");

            criadoInicio = new DateTimeOffset(
                dataCriacao.ToDateTime(TimeOnly.MinValue),
                TimeSpan.Zero);
            criadoFim = criadoInicio.Value.AddDays(1);
        }

        var resultado = await _GerenciadorLinks.Listar(
            new FiltroLinksDTO(
                busca,
                pasta,
                etiqueta,
                status,
                criadoInicio,
                criadoFim,
                pagina,
                tamanhoPagina,
                agora),
            cancellationToken);
        int totalItens = resultado.TotalItens;
        int totalPaginas = (int)Math.Ceiling(totalItens / (double)tamanhoPagina);

        return Ok(new ResultadoPaginadoDTO<LinkEncurtadoDTO>(
            resultado.Itens,
            totalItens,
            pagina,
            tamanhoPagina,
            totalPaginas));
    }

    [HttpGet("export.csv")]
    public async Task<IActionResult> ExportarCsv(CancellationToken cancellationToken)
    {
        var links = await _GerenciadorLinks.ListarParaExportacao(cancellationToken);

        return File(
            OrganizacaoLinks.GerarCsv(links),
            "text/csv; charset=utf-8",
            $"linkpulse-{_Relogio.GetUtcNow():yyyy-MM-dd}.csv");
    }

    [HttpGet("{codigo}/stats")]
    public async Task<IActionResult> ObterEstatisticas(string codigo, int dias = 30)
    {
        CancellationToken cancellationToken = HttpContext.RequestAborted;
        var estatisticas = await _AnalisadorLinks.ObterEstatisticas(
            codigo,
            dias,
            cancellationToken);
        return estatisticas is null ? NotFound() : Ok(estatisticas);
    }

    [HttpPatch("{codigo}/toggle")]
    public async Task<IActionResult> AlternarAtivo(
        string codigo,
        CancellationToken cancellationToken)
    {
        var link = await _GerenciadorLinks.AlternarEstado(codigo, cancellationToken);
        if (link is null)
            return NotFound();

        return Ok(link);
    }

    [HttpPatch("{codigo}/expiration")]
    public async Task<IActionResult> AtualizarExpiracao(
        string codigo,
        AtualizarExpiracaoDTO requisicao,
        CancellationToken cancellationToken)
    {
        if (requisicao.ExpiraEm is { } expiraEm && expiraEm <= _Relogio.GetUtcNow())
        {
            return Problem(
                statusCode: StatusCodes.Status400BadRequest,
                title: "Data de expiração inválida",
                detail: "A nova data de expiração deve ser no futuro.");
        }

        var link = await _GerenciadorLinks.AlterarExpiracao(
            new AlteracaoExpiracaoLinkDTO(codigo, requisicao.ExpiraEm),
            cancellationToken);
        if (link is null)
            return NotFound();

        return Ok(link);
    }

    [HttpPatch("{codigo}/metadata")]
    public async Task<IActionResult> AtualizarMetadados(
        string codigo,
        AtualizarMetadadosLinkDTO requisicao,
        CancellationToken cancellationToken)
    {
        var validacao = await _ValidadorMetadados.ValidateAsync(requisicao, cancellationToken);
        if (!validacao.IsValid)
            return ValidationProblem(new ValidationProblemDetails(validacao.ToDictionary()));

        var link = await _GerenciadorLinks.AtualizarMetadados(
            codigo,
            requisicao,
            cancellationToken);
        if (link is null)
            return NotFound();

        return Ok(link);
    }

    [HttpDelete("{codigo}")]
    public async Task<IActionResult> Excluir(
        string codigo,
        CancellationToken cancellationToken)
    {
        bool excluido = await _GerenciadorLinks.Excluir(codigo, cancellationToken);
        if (!excluido)
            return NotFound();

        return NoContent();
    }

    [HttpDelete("clear-all")]
    public async Task<IActionResult> ExcluirTodos(bool confirmar = false)
    {
        CancellationToken cancellationToken = HttpContext.RequestAborted;
        if (!confirmar)
        {
            return Problem(
                statusCode: StatusCodes.Status400BadRequest,
                title: "Confirmação necessária",
                detail: "Inclua '?confirmar=true' para confirmar a exclusão de todos os links.");
        }

        /* As chaves estrangeiras removem cliques e pendências junto com cada link. */
        await _GerenciadorLinks.ExcluirTodos(cancellationToken);

        return NoContent();
    }
}
