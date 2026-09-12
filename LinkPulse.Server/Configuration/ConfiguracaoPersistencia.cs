using Dapper;
using LinkPulse.Server.Data;
using LinkPulse.Server.Interfaces;
using LinkPulse.Server.Repositories;
using LinkPulse.Server.Security;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace LinkPulse.Server.Configuration;

/// <summary>
/// Configura o acesso ao PostgreSQL e os repositórios da aplicação.
/// </summary>
public static class ConfiguracaoPersistencia
{
    public static WebApplicationBuilder AdicionarPersistencia(this WebApplicationBuilder builder)
    {
        // O banco usa snake_case; esta opção permite mapear, por exemplo,
        // "criado_em" para a propriedade C# "CriadoEm".
        DefaultTypeMap.MatchNamesWithUnderscores = true;

        // O Npgsql lê timestamptz como DateTime UTC. O handler mantém DateTimeOffset
        // no restante da aplicação e normaliza as escritas para UTC.
        SqlMapper.AddTypeHandler(new DateTimeOffsetTypeHandler());

        builder.Services.AddHttpContextAccessor();
        builder.Services.AddScoped<ContextoAcessoBanco>();

        builder.Services.AddSingleton(services =>
            NpgsqlDataSource.Create(ObterStringConexao(services)));
        builder.Services.AddScoped<DbSession>();

        // O DbContext é usado pelas migrations e pelo health check. As consultas da
        // aplicação continuam sendo executadas pelos repositórios com Dapper.
        builder.Services.AddDbContext<LinkPulseDbContext>((services, options) =>
            options.UseNpgsql(ObterStringConexao(services)));

        builder.Services.AddHealthChecks()
            .AddDbContextCheck<LinkPulseDbContext>("database", tags: ["ready"]);

        builder.Services.AddScoped<ILink, LinkRepositorio>();
        builder.Services.AddScoped<IClique, CliqueRepositorio>();
        builder.Services.AddScoped<IUsuario, UsuarioRepositorio>();

        return builder;
    }

    private static string ObterStringConexao(IServiceProvider services)
    {
        var configuracao = services.GetRequiredService<IConfiguration>();
        return configuracao.GetConnectionString(Settings.NomeConexao)
            ?? throw new InvalidOperationException(
                "Configure a conexão PostgreSQL limitada 'linkpulse-runtime'. Execute o migrador antes do servidor.");
    }
}
