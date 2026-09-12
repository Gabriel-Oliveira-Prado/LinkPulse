using Dapper;
using LinkPulse.Server.Data;
using LinkPulse.Server.Interfaces;
using LinkPulse.Server.Models;
using System.Data;
namespace LinkPulse.Server.Repositories;

public sealed class UsuarioRepositorio : IUsuario
{
    private readonly DbSession _session;
    public UsuarioRepositorio(DbSession session)
    {
        _session = session;
    }
    public async Task<bool> EmailExiste(string emailNormalizado, CancellationToken cancellationToken)
    {
        await _session.Abrir(cancellationToken);
        var parametros = new DynamicParameters();
        parametros.Add("email_normalizado", emailNormalizado, DbType.String);
        parametros.Add("existe", false, DbType.Boolean, ParameterDirection.InputOutput);
        return await _session.Connection.QuerySingleAsync<bool>(new CommandDefinition("linkpulse.sp_usuario_email_existe", parametros, commandType: CommandType.StoredProcedure, cancellationToken: cancellationToken));
    }
    public async Task<Usuario?> ConsultarPorEmail(string emailNormalizado, CancellationToken cancellationToken)
    {
        var parametros = new DynamicParameters();
        parametros.Add("email_normalizado", emailNormalizado, DbType.String);
        return await _session.ExecutarConsultaJson<Usuario>("linkpulse.sp_consultar_usuario_por_email", parametros, cancellationToken);
    }
    public async Task<Usuario?> ConsultarPorId(Guid id, CancellationToken cancellationToken)
    {
        var parametros = new DynamicParameters();
        parametros.Add("id", id, DbType.Guid);
        return await _session.ExecutarConsultaJson<Usuario>("linkpulse.sp_consultar_usuario_por_id", parametros, cancellationToken);
    }
    public async Task<string?> ConsultarSelo(Guid id, CancellationToken cancellationToken)
    {
        await _session.Abrir(cancellationToken);
        var parametros = new DynamicParameters();
        parametros.Add("id", id, DbType.Guid);
        parametros.Add("selo_seguranca", value: null, DbType.String, ParameterDirection.InputOutput);
        return await _session.Connection.QuerySingleAsync<string?>(new CommandDefinition("linkpulse.sp_consultar_selo_usuario", parametros, commandType: CommandType.StoredProcedure, cancellationToken: cancellationToken));
    }
    public async Task Cadastrar(Usuario usuario, CancellationToken cancellationToken)
    {
        await _session.Abrir(cancellationToken);
        var parametros = new DynamicParameters();
        parametros.Add("id", usuario.Id, DbType.Guid);
        parametros.Add("id_proprietario", usuario.IdProprietario, DbType.String);
        parametros.Add("email", usuario.Email, DbType.String);
        parametros.Add("email_normalizado", usuario.EmailNormalizado, DbType.String);
        parametros.Add("hash_senha", usuario.HashSenha, DbType.String);
        parametros.Add("hash_codigo_recuperacao", usuario.HashCodigoRecuperacao, DbType.String);
        parametros.Add("selo_seguranca", usuario.SeloSeguranca, DbType.String);
        parametros.Add("criado_em", usuario.CriadoEm, DbType.DateTimeOffset);
        await _session.Connection.ExecuteAsync(new CommandDefinition("linkpulse.sp_cadastrar_usuario", parametros, commandType: CommandType.StoredProcedure, cancellationToken: cancellationToken));
    }
    public async Task Salvar(Usuario usuario, bool vincularLinksVisitante, CancellationToken cancellationToken)
    {
        await _session.Abrir(cancellationToken);
        var parametros = new DynamicParameters();
        parametros.Add("id", usuario.Id, DbType.Guid);
        parametros.Add("hash_senha", usuario.HashSenha, DbType.String);
        parametros.Add("hash_codigo_recuperacao", usuario.HashCodigoRecuperacao, DbType.String);
        parametros.Add("selo_seguranca", usuario.SeloSeguranca, DbType.String);
        parametros.Add("tentativas_falhas_login", usuario.TentativasFalhasLogin, DbType.Int32);
        parametros.Add("bloqueado_ate", usuario.BloqueadoAte, DbType.DateTimeOffset);
        parametros.Add("vincular_links_visitante", vincularLinksVisitante, DbType.Boolean);
        await _session.Connection.ExecuteAsync(new CommandDefinition("linkpulse.sp_salvar_usuario", parametros, commandType: CommandType.StoredProcedure, cancellationToken: cancellationToken));
    }
    public async Task Excluir(Guid id, CancellationToken cancellationToken)
    {
        await _session.Abrir(cancellationToken);
        var parametros = new DynamicParameters();
        parametros.Add("id", id, DbType.Guid);
        await _session.Connection.ExecuteAsync(new CommandDefinition("linkpulse.sp_excluir_usuario", parametros, commandType: CommandType.StoredProcedure, cancellationToken: cancellationToken));
    }
}
