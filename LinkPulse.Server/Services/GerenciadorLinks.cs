using LinkPulse.Server.Domain;
using LinkPulse.Server.Dtos;
using LinkPulse.Server.Interfaces;
using LinkPulse.Server.Models;
using Npgsql;

namespace LinkPulse.Server.Services;

public sealed class GerenciadorLinks
{
    private const string CodigoLimiteLinksVisitante = "LP003";
    private const string CodigoSessaoVisitanteConvertida = "LP004";
    private const int MaximoTentativasCodigo = 10;
    private readonly ILink _LinkRepositorio;
    private readonly IConfiguration _Configuracao;
    private readonly TimeProvider _Relogio;

    public GerenciadorLinks(
        ILink linkRepositorio,
        IConfiguration configuracao,
        TimeProvider relogio)
    {
        _LinkRepositorio = linkRepositorio;
        _Configuracao = configuracao;
        _Relogio = relogio;
    }

    public async Task<LinkEncurtadoDTO> Criar(
        CriarLinkDTO requisicao,
        string idProprietario,
        Guid? idUsuario,
        CancellationToken cancellationToken)
    {
        if (!OrganizacaoLinks.TentarNormalizarDominioPermitido(
                requisicao.DominioPersonalizado,
                _Configuracao,
                out string? dominioPersonalizado))
        {
            throw new DominioPersonalizadoNaoPermitidoException(
                requisicao.DominioPersonalizado);
        }

        string? codigoPersonalizado = requisicao.CodigoPersonalizado?.Trim();
        int tentativas = codigoPersonalizado is null ? MaximoTentativasCodigo : 1;

        for (int tentativa = 0; tentativa < tentativas; tentativa++)
        {
            var link = new LinkEncurtado
            {
                Id = Guid.NewGuid(),
                IdUsuario = idUsuario,
                IdProprietario = idProprietario,
                Codigo = codigoPersonalizado ?? GeradorCodigo.Gerar(7),
                UrlOriginal = ValidadorSegurancaUrl.NormalizarUrl(requisicao.UrlOriginal!),
                DominioPersonalizado = dominioPersonalizado,
                Pasta = OrganizacaoLinks.NormalizarPasta(requisicao.Pasta),
                Etiquetas = OrganizacaoLinks.SerializarEtiquetas(requisicao.Etiquetas),
                CriadoEm = _Relogio.GetUtcNow(),
                ExpiraEm = requisicao.ExpiraEm,
                Ativo = true
            };

            try
            {
                await Salvar(link, cancellationToken);
                return MontarLinkDTO(link, 0);
            }
            catch (CodigoLinkEmUsoException) when (codigoPersonalizado is null)
            {
            }
        }

        throw new FalhaGeracaoCodigoException();
    }

    public Task<LinkEncurtadoDTO?> Consultar(
        string codigo,
        CancellationToken cancellationToken) =>
        _LinkRepositorio.Consultar(codigo, cancellationToken);

    public Task<ResultadoConsultaLinksDTO> Listar(
        FiltroLinksDTO filtro,
        CancellationToken cancellationToken) =>
        _LinkRepositorio.Listar(filtro, cancellationToken);

    public Task<List<LinkEncurtadoDTO>> ListarParaExportacao(
        CancellationToken cancellationToken) =>
        _LinkRepositorio.ListarParaExportacao(cancellationToken);

    public Task<DadosRedirecionamentoDTO?> ConsultarRedirecionamento(
        ConsultaRedirecionamentoDTO consulta,
        CancellationToken cancellationToken) =>
        _LinkRepositorio.ConsultarRedirecionamento(consulta, cancellationToken);

    public Task<LinkEncurtadoDTO?> AlternarEstado(
        string codigo,
        CancellationToken cancellationToken) =>
        _LinkRepositorio.AlternarEstado(codigo, cancellationToken);

    public Task<LinkEncurtadoDTO?> AlterarExpiracao(
        AlteracaoExpiracaoLinkDTO alteracao,
        CancellationToken cancellationToken) =>
        _LinkRepositorio.AlterarExpiracao(alteracao, cancellationToken);

    public async Task<LinkEncurtadoDTO?> AtualizarMetadados(
        string codigo,
        AtualizarMetadadosLinkDTO requisicao,
        CancellationToken cancellationToken)
    {
        if (!OrganizacaoLinks.TentarNormalizarDominioPermitido(
                requisicao.DominioPersonalizado,
                _Configuracao,
                out string? dominioPersonalizado))
        {
            throw new DominioPersonalizadoNaoPermitidoException(
                requisicao.DominioPersonalizado);
        }

        string? pasta = OrganizacaoLinks.NormalizarPasta(requisicao.Pasta);
        string etiquetas = OrganizacaoLinks.SerializarEtiquetas(requisicao.Etiquetas);
        return await _LinkRepositorio.AlterarMetadados(
            new AlteracaoMetadadosLinkDTO(
                codigo,
                pasta,
                etiquetas,
                dominioPersonalizado),
            cancellationToken);
    }

    public Task<bool> Excluir(string codigo, CancellationToken cancellationToken) =>
        _LinkRepositorio.Excluir(codigo, cancellationToken);

    public Task ExcluirTodos(CancellationToken cancellationToken) =>
        _LinkRepositorio.ExcluirTodos(cancellationToken);

    private async Task Salvar(LinkEncurtado link, CancellationToken cancellationToken)
    {
        try
        {
            await _LinkRepositorio.Salvar(
                link,
                LimitesUso.LinksVisitante,
                cancellationToken);
        }
        catch (PostgresException exception) when (
            exception.SqlState == PostgresErrorCodes.UniqueViolation &&
            exception.ConstraintName == "IX_LinksEncurtados_Codigo")
        {
            throw new CodigoLinkEmUsoException(link.Codigo, exception);
        }
        catch (PostgresException exception) when (
            exception.SqlState == CodigoLimiteLinksVisitante)
        {
            throw new LimiteLinksVisitanteException(exception);
        }
        catch (PostgresException exception) when (
            exception.SqlState == CodigoSessaoVisitanteConvertida)
        {
            throw new SessaoVisitanteConvertidaException(exception);
        }
    }

    private static LinkEncurtadoDTO MontarLinkDTO(LinkEncurtado link, int totalCliques) => new()
    {
        Id = link.Id,
        Codigo = link.Codigo,
        UrlOriginal = link.UrlOriginal,
        CriadoEm = link.CriadoEm,
        ExpiraEm = link.ExpiraEm,
        Ativo = link.Ativo,
        TotalCliques = totalCliques,
        Pasta = link.Pasta,
        Etiquetas = [.. OrganizacaoLinks.DesserializarEtiquetas(link.Etiquetas)],
        DominioPersonalizado = link.DominioPersonalizado
    };

}
