using Dapper;
using LinkPulse.Server.Data;
using LinkPulse.Server.Dtos;
using LinkPulse.Server.Interfaces;
using LinkPulse.Server.Models;
using System.Data;
namespace LinkPulse.Server.Repositories;

public sealed class LinkRepositorio : ILink
{
    private readonly DbSession _session;
    public LinkRepositorio(DbSession session)
    {
        _session = session;
    }
    public async Task Salvar(LinkEncurtado link, int limiteVisitante, CancellationToken cancellationToken)
    {
        await _session.Abrir(cancellationToken);
        var parametros = new DynamicParameters();
        parametros.Add("id", link.Id, DbType.Guid);
        parametros.Add("codigo", link.Codigo, DbType.String);
        parametros.Add("url_original", link.UrlOriginal, DbType.String);
        parametros.Add("dominio", link.DominioPersonalizado, DbType.String);
        parametros.Add("pasta", link.Pasta, DbType.String);
        parametros.Add("etiquetas", link.Etiquetas, DbType.String);
        parametros.Add("criado_em", link.CriadoEm, DbType.DateTimeOffset);
        parametros.Add("expira_em", link.ExpiraEm, DbType.DateTimeOffset);
        parametros.Add("ativo", link.Ativo, DbType.Boolean);
        parametros.Add("limite_visitante", limiteVisitante, DbType.Int32);
        await _session.Connection.ExecuteAsync(new CommandDefinition("linkpulse.sp_salvar_link", parametros, commandType: CommandType.StoredProcedure, cancellationToken: cancellationToken));
    }
    public async Task<LinkEncurtadoDTO?> Consultar(string codigo, CancellationToken cancellationToken)
    {
        var parametros = new DynamicParameters();
        parametros.Add("codigo", codigo, DbType.String);
        return await _session.ExecutarConsultaJson<LinkEncurtadoDTO>("linkpulse.sp_consultar_link_privado", parametros, cancellationToken);
    }
    public async Task<ResultadoConsultaLinksDTO> Listar(FiltroLinksDTO filtro, CancellationToken cancellationToken)
    {
        var parametros = new DynamicParameters();
        parametros.Add("busca", filtro.Busca, DbType.String);
        parametros.Add("pasta", filtro.Pasta, DbType.String);
        parametros.Add("etiqueta", filtro.Etiqueta, DbType.String);
        parametros.Add("status", filtro.Status, DbType.String);
        parametros.Add("criado_inicio", filtro.CriadoInicio, DbType.DateTimeOffset);
        parametros.Add("criado_fim", filtro.CriadoFim, DbType.DateTimeOffset);
        parametros.Add("pagina", filtro.Pagina, DbType.Int32);
        parametros.Add("tamanho", filtro.TamanhoPagina, DbType.Int32);
        parametros.Add("agora", filtro.Agora, DbType.DateTimeOffset);
        var resultado = await _session.ExecutarConsultaPaginadaJson<LinkEncurtadoDTO>("linkpulse.sp_consultar_links", parametros, cancellationToken);
        return new ResultadoConsultaLinksDTO(resultado.Itens, resultado.Total);
    }
    public async Task<List<LinkEncurtadoDTO>> ListarParaExportacao(CancellationToken cancellationToken)
    {
        var parametros = new DynamicParameters();
        return await _session.ExecutarConsultaListaJson<LinkEncurtadoDTO>("linkpulse.sp_consultar_links_exportacao", parametros, cancellationToken);
    }
    public async Task<DadosRedirecionamentoDTO?> ConsultarRedirecionamento(ConsultaRedirecionamentoDTO consulta, CancellationToken cancellationToken)
    {
        var parametros = new DynamicParameters();
        parametros.Add("codigo", consulta.Codigo, DbType.String);
        parametros.Add("dominio", consulta.Dominio, DbType.String);
        return await _session.ExecutarConsultaJson<DadosRedirecionamentoDTO>("linkpulse.sp_consultar_redirecionamento", parametros, cancellationToken);
    }
    public async Task<LinkEncurtadoDTO?> AlternarEstado(string codigo, CancellationToken cancellationToken)
    {
        var parametros = new DynamicParameters();
        parametros.Add("codigo", codigo, DbType.String);
        return await _session.ExecutarConsultaJson<LinkEncurtadoDTO>("linkpulse.sp_alternar_estado_link", parametros, cancellationToken);
    }
    public async Task<LinkEncurtadoDTO?> AlterarExpiracao(AlteracaoExpiracaoLinkDTO alteracao, CancellationToken cancellationToken)
    {
        var parametros = new DynamicParameters();
        parametros.Add("codigo", alteracao.Codigo, DbType.String);
        parametros.Add("expira_em", alteracao.ExpiraEm, DbType.DateTimeOffset);
        return await _session.ExecutarConsultaJson<LinkEncurtadoDTO>("linkpulse.sp_alterar_expiracao_link", parametros, cancellationToken);
    }
    public async Task<LinkEncurtadoDTO?> AlterarMetadados(AlteracaoMetadadosLinkDTO alteracao, CancellationToken cancellationToken)
    {
        var parametros = new DynamicParameters();
        parametros.Add("codigo", alteracao.Codigo, DbType.String);
        parametros.Add("pasta", alteracao.Pasta, DbType.String);
        parametros.Add("etiquetas", alteracao.Etiquetas, DbType.String);
        parametros.Add("dominio", alteracao.Dominio, DbType.String);
        return await _session.ExecutarConsultaJson<LinkEncurtadoDTO>("linkpulse.sp_alterar_metadados_link", parametros, cancellationToken);
    }
    public async Task<bool> Excluir(string codigo, CancellationToken cancellationToken)
    {
        await _session.Abrir(cancellationToken);
        var parametros = new DynamicParameters();
        parametros.Add("codigo", codigo, DbType.String);
        parametros.Add("excluido", false, DbType.Boolean, ParameterDirection.InputOutput);
        return await _session.Connection.QuerySingleAsync<bool>(new CommandDefinition("linkpulse.sp_excluir_link", parametros, commandType: CommandType.StoredProcedure, cancellationToken: cancellationToken));
    }
    public async Task ExcluirTodos(CancellationToken cancellationToken)
    {
        await _session.Abrir(cancellationToken);
        await _session.Connection.ExecuteAsync(new CommandDefinition("linkpulse.sp_excluir_links", commandType: CommandType.StoredProcedure, cancellationToken: cancellationToken));
    }
}
