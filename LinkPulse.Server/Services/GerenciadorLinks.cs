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
    private readonly TimeProvider _Relogio;
    private readonly LinkCache _Cache;

    public GerenciadorLinks(
        ILink linkRepositorio,
        TimeProvider relogio,
        LinkCache cache)
    {
        _LinkRepositorio = linkRepositorio;
        _Relogio = relogio;
        _Cache = cache;
    }

    public async Task<LinkEncurtadoDTO> Criar(
        CriarLinkDTO requisicao,
        string idProprietario,
        Guid? idUsuario,
        CancellationToken cancellationToken)
    {
        if (!OrganizacaoLinks.TentarNormalizarDominio(
                requisicao.DominioPersonalizado,
                out string? dominioPersonalizado))
        {
            throw new DominioPersonalizadoInvalidoException(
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

    public async Task<DadosRedirecionamentoDTO?> ConsultarRedirecionamento(
        ConsultaRedirecionamentoDTO consulta,
        CancellationToken cancellationToken)
    {
        // A chave do cache usa apenas o código; domínios personalizados são
        // consultados no banco para conferir também o host de cada acesso.
        if (consulta.Dominio is not null)
            return await _LinkRepositorio.ConsultarRedirecionamento(consulta, cancellationToken);

        var link = await _Cache.Obter(consulta.Codigo);
        if (link is not null)
            return link;

        link = await _LinkRepositorio.ConsultarRedirecionamento(consulta, cancellationToken);
        if (link is { Ativo: true })
            await _Cache.Salvar(consulta.Codigo, link);
        return link;
    }

    public Task<LinkEncurtadoDTO?> AlternarEstado(
        string codigo,
        CancellationToken cancellationToken) =>
        InvalidarCacheAposAlteracao(_LinkRepositorio.AlternarEstado(codigo, cancellationToken));

    public Task<LinkEncurtadoDTO?> AlterarExpiracao(
        AlteracaoExpiracaoLinkDTO alteracao,
        CancellationToken cancellationToken) =>
        InvalidarCacheAposAlteracao(_LinkRepositorio.AlterarExpiracao(alteracao, cancellationToken));

    public async Task<LinkEncurtadoDTO?> AtualizarMetadados(
        string codigo,
        AtualizarMetadadosLinkDTO requisicao,
        CancellationToken cancellationToken)
    {
        if (!OrganizacaoLinks.TentarNormalizarDominio(
                requisicao.DominioPersonalizado,
                out string? dominioPersonalizado))
        {
            throw new DominioPersonalizadoInvalidoException(
                requisicao.DominioPersonalizado);
        }

        string? pasta = OrganizacaoLinks.NormalizarPasta(requisicao.Pasta);
        string etiquetas = OrganizacaoLinks.SerializarEtiquetas(requisicao.Etiquetas);
        return await InvalidarCacheAposAlteracao(_LinkRepositorio.AlterarMetadados(
            new AlteracaoMetadadosLinkDTO(
                codigo,
                pasta,
                etiquetas,
                dominioPersonalizado),
            cancellationToken));
    }

    public async Task<bool> Excluir(string codigo, CancellationToken cancellationToken)
    {
        bool excluido = await _LinkRepositorio.Excluir(codigo, cancellationToken);
        if (excluido)
            await _Cache.Remover(codigo);
        return excluido;
    }

    public async Task ExcluirTodos(CancellationToken cancellationToken)
    {
        await _LinkRepositorio.ExcluirTodos(cancellationToken);
        await _Cache.Limpar();
    }

    private async Task<LinkEncurtadoDTO?> InvalidarCacheAposAlteracao(Task<LinkEncurtadoDTO?> operacao)
    {
        var link = await operacao;
        if (link is not null)
            await _Cache.Remover(link.Codigo);
        return link;
    }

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
