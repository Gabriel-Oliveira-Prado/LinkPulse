using Dapper;
using LinkPulse.Server.Data;
using LinkPulse.Server.Dtos;
using LinkPulse.Server.Interfaces;
using LinkPulse.Server.Models;
using System.Data;
namespace LinkPulse.Server.Repositories;

public sealed class CliqueRepositorio : IClique
{
    private readonly DbSession _session;
    public CliqueRepositorio(DbSession session)
    {
        _session = session;
    }
    public async Task SalvarPendente(CliquePendente clique, CancellationToken cancellationToken)
    {
        await _session.Abrir(cancellationToken);
        var parametros = new DynamicParameters();
        parametros.Add("id", clique.Id, DbType.Guid);
        parametros.Add("id_link", clique.IdLink, DbType.Guid);
        parametros.Add("registrado_em", clique.RegistradoEm, DbType.DateTimeOffset);
        parametros.Add("referenciador", clique.Referenciador, DbType.String);
        parametros.Add("tipo_dispositivo", clique.TipoDispositivo, DbType.String);
        parametros.Add("origem_acesso", clique.OrigemAcesso, DbType.String);
        await _session.Connection.ExecuteAsync(new CommandDefinition("linkpulse.sp_salvar_clique_pendente", parametros, commandType: CommandType.StoredProcedure, cancellationToken: cancellationToken));
    }
    public async Task<int> ProcessarPendentes(int limite, CancellationToken cancellationToken)
    {
        await _session.Abrir(cancellationToken);
        var parametros = new DynamicParameters();
        parametros.Add("limite", limite, DbType.Int32);
        parametros.Add("processados", 0, DbType.Int32, ParameterDirection.InputOutput);
        return await _session.Connection.QuerySingleAsync<int>(new CommandDefinition("linkpulse.sp_processar_cliques_pendentes", parametros, commandType: CommandType.StoredProcedure, cancellationToken: cancellationToken));
    }
    public async Task<DateTimeOffset?> ConsultarPrimeiroClique(Guid idLink, CancellationToken cancellationToken)
    {
        await _session.Abrir(cancellationToken);
        var parametros = new DynamicParameters();
        parametros.Add("id_link", idLink, DbType.Guid);
        parametros.Add("registrado_em", value: null, DbType.DateTimeOffset, ParameterDirection.InputOutput);
        return await _session.Connection.QuerySingleAsync<DateTimeOffset?>(new CommandDefinition("linkpulse.sp_consultar_primeiro_clique", parametros, commandType: CommandType.StoredProcedure, cancellationToken: cancellationToken));
    }
    public async Task<List<CliquesPorDiaDTO>> ConsultarCliquesPorDia(ConsultaCliquesPorDiaDTO consulta, CancellationToken cancellationToken)
    {
        var parametros = new DynamicParameters();
        parametros.Add("id_link", consulta.IdLink, DbType.Guid);
        parametros.Add("inicio", consulta.Inicio, DbType.DateTimeOffset);
        parametros.Add("fim", consulta.Fim, DbType.DateTimeOffset);
        return await _session.ExecutarConsultaListaJson<CliquesPorDiaDTO>("linkpulse.sp_consultar_cliques_por_dia", parametros, cancellationToken);
    }
    public async Task<List<ReferenciadorDTO>> ConsultarReferenciadores(ConsultaReferenciadoresDTO consulta, CancellationToken cancellationToken)
    {
        var parametros = new DynamicParameters();
        parametros.Add("id_link", consulta.IdLink, DbType.Guid);
        parametros.Add("inicio", consulta.Inicio, DbType.DateTimeOffset);
        parametros.Add("fim", consulta.Fim, DbType.DateTimeOffset);
        return await _session.ExecutarConsultaListaJson<ReferenciadorDTO>("linkpulse.sp_consultar_referenciadores", parametros, cancellationToken);
    }
    public async Task<List<DistribuicaoDispositivoDTO>> ConsultarDispositivos(ConsultaDispositivosDTO consulta, CancellationToken cancellationToken)
    {
        var parametros = new DynamicParameters();
        parametros.Add("id_link", consulta.IdLink, DbType.Guid);
        parametros.Add("inicio", consulta.Inicio, DbType.DateTimeOffset);
        parametros.Add("fim", consulta.Fim, DbType.DateTimeOffset);
        parametros.Add("somente_qr", consulta.SomenteQr, DbType.Boolean);
        return await _session.ExecutarConsultaListaJson<DistribuicaoDispositivoDTO>("linkpulse.sp_consultar_dispositivos", parametros, cancellationToken);
    }
    public async Task<List<DistribuicaoOrigemAcessoDTO>> ConsultarOrigens(ConsultaOrigensDTO consulta, CancellationToken cancellationToken)
    {
        var parametros = new DynamicParameters();
        parametros.Add("id_link", consulta.IdLink, DbType.Guid);
        parametros.Add("inicio", consulta.Inicio, DbType.DateTimeOffset);
        parametros.Add("fim", consulta.Fim, DbType.DateTimeOffset);
        return await _session.ExecutarConsultaListaJson<DistribuicaoOrigemAcessoDTO>("linkpulse.sp_consultar_origens", parametros, cancellationToken);
    }
    public async Task<ResultadoLimpezaAnalyticsDTO> ExcluirAnalyticsExpiradosDeVisitantes(DateTimeOffset limite, CancellationToken cancellationToken)
    {
        await _session.Abrir(cancellationToken);
        var parametros = new DynamicParameters();
        parametros.Add("limite", limite, DbType.DateTimeOffset);
        parametros.Add("cliques_excluidos", 0, DbType.Int32, ParameterDirection.InputOutput);
        parametros.Add("pendentes_excluidos", 0, DbType.Int32, ParameterDirection.InputOutput);
        return await _session.Connection.QuerySingleAsync<ResultadoLimpezaAnalyticsDTO>(new CommandDefinition("linkpulse.sp_excluir_analytics_visitantes_expirados", parametros, commandType: CommandType.StoredProcedure, cancellationToken: cancellationToken));
    }
}
