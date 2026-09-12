using Dapper;
using LinkPulse.Server.Security;
using Npgsql;
using System.Data;
namespace LinkPulse.Server.Data;

public sealed class DbSession : IAsyncDisposable
{
    private readonly NpgsqlDataSource _fonteDados;
    private readonly ContextoAcessoBanco _contextoAcesso;
    private NpgsqlConnection? _conexao;
    private (string Escopo, string IdProprietario, string IdUsuario)? _contextoAplicado;
    public DbSession(
        NpgsqlDataSource fonteDados,
        ContextoAcessoBanco contextoAcesso)
    {
        _fonteDados = fonteDados;
        _contextoAcesso = contextoAcesso;
    }
    public NpgsqlConnection Connection => _conexao
        ?? throw new InvalidOperationException("A sessão do banco ainda não foi aberta.");

    /// <summary>
    /// Executa uma procedure cujo parâmetro de saída "resultado" contém JSON.
    /// Assim, os repositórios não precisam repetir a leitura e a desserialização.
    /// </summary>
    public async Task<T?> ExecutarConsultaJson<T>(string nomeProcedure,DynamicParameters parametros,CancellationToken cancellationToken)
    {
        await Abrir(cancellationToken);
        parametros.Add("resultado", value: null, DbType.String, ParameterDirection.InputOutput);
        string? resultado = await Connection.QuerySingleAsync<string?>(new CommandDefinition(
            nomeProcedure,
            parametros,
            commandType: CommandType.StoredProcedure,
            cancellationToken: cancellationToken));

        return ConversorJson.Converter<T>(resultado);
    }

    public async Task<List<T>> ExecutarConsultaListaJson<T>(
        string nomeProcedure,
        DynamicParameters parametros,
        CancellationToken cancellationToken) =>
        await ExecutarConsultaJson<List<T>>(
            nomeProcedure,
            parametros,
            cancellationToken) ?? [];

    public async Task<(List<T> Itens, int Total)> ExecutarConsultaPaginadaJson<T>(
        string nomeProcedure,
        DynamicParameters parametros,
        CancellationToken cancellationToken)
    {
        await Abrir(cancellationToken);
        parametros.Add("itens", value: null, DbType.String, ParameterDirection.InputOutput);
        parametros.Add("total", 0, DbType.Int32, ParameterDirection.InputOutput);

        var resultado = await Connection.QuerySingleAsync<RetornoConsultaPaginada>(
            new CommandDefinition(
                nomeProcedure,
                parametros,
                commandType: CommandType.StoredProcedure,
                cancellationToken: cancellationToken));

        return (ConversorJson.Converter<List<T>>(resultado.Itens) ?? [], resultado.Total);
    }

    public async Task Abrir(CancellationToken cancellationToken = default)
    {
        var contexto = _contextoAcesso.Obter();
        if (_conexao is { State: ConnectionState.Open })
        {
            if (_contextoAplicado != contexto)
            {
                await AplicarContexto(_conexao, contexto, cancellationToken);
                _contextoAplicado = contexto;
            }

            return;
        }
        if (_conexao is not null)
            await _conexao.DisposeAsync();
        var conexao = await _fonteDados.OpenConnectionAsync(cancellationToken);
        try
        {
            await AplicarContexto(conexao, contexto, cancellationToken);
            _conexao = conexao;
            _contextoAplicado = contexto;
        }
        catch
        {
            await conexao.DisposeAsync();
            throw;
        }
    }
    private static async Task AplicarContexto(NpgsqlConnection conexao, (string Escopo, string IdProprietario, string IdUsuario) contexto, CancellationToken cancellationToken)
    {
        var parametros = new DynamicParameters();
        parametros.Add("escopo", contexto.Escopo, DbType.String);
        parametros.Add("id_proprietario", contexto.IdProprietario, DbType.String);
        parametros.Add("id_usuario", contexto.IdUsuario, DbType.String);
        await conexao.ExecuteAsync(new CommandDefinition("linkpulse.sp_definir_contexto_sessao", parametros, commandType: CommandType.StoredProcedure, cancellationToken: cancellationToken));
    }
    public async ValueTask DisposeAsync()
    {
        if (_conexao is not null)
            await _conexao.DisposeAsync();
    }
}
