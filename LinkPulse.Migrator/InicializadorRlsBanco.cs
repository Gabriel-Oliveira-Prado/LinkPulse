using LinkPulse.Server.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

namespace LinkPulse.Migrator;

public static class InicializadorRlsBanco
{
    public const string PerfilAplicacao = "linkpulse_app";

    public static async Task ProvisionarPerfilAplicacao(
        LinkPulseDbContext banco,
        string senhaPerfilAplicacao,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(senhaPerfilAplicacao) || senhaPerfilAplicacao.Length < 24)
        {
            throw new InvalidOperationException(
                "Database:AppRolePassword deve possuir pelo menos 24 caracteres.");
        }

        await banco.Database.OpenConnectionAsync(cancellationToken);
        try
        {
            await using var transacao = await banco.Database.BeginTransactionAsync(cancellationToken);
            await using (var comandoSenha = banco.Database.GetDbConnection().CreateCommand())
            {
                comandoSenha.Transaction = transacao.GetDbTransaction();
                comandoSenha.CommandText =
                    "SELECT set_config('linkpulse.bootstrap_password', @password, true);";
                var parametro = comandoSenha.CreateParameter();
                parametro.ParameterName = "password";
                parametro.Value = senhaPerfilAplicacao;
                comandoSenha.Parameters.Add(parametro);
                await comandoSenha.ExecuteNonQueryAsync(cancellationToken);
            }

            await banco.Database.ExecuteSqlRawAsync(SqlPerfilAplicacao, cancellationToken);
            await transacao.CommitAsync(cancellationToken);
        }
        finally
        {
            await banco.Database.CloseConnectionAsync();
        }
    }

    private const string SqlPerfilAplicacao = """
        DO $role$
        BEGIN
          IF NOT EXISTS (SELECT 1 FROM pg_roles WHERE rolname = 'linkpulse_app') THEN
            CREATE ROLE linkpulse_app
              LOGIN NOSUPERUSER NOCREATEDB NOCREATEROLE NOINHERIT NOREPLICATION NOBYPASSRLS;
          END IF;

          EXECUTE format(
            'ALTER ROLE linkpulse_app WITH LOGIN NOSUPERUSER NOCREATEDB NOCREATEROLE NOINHERIT NOREPLICATION NOBYPASSRLS PASSWORD %L',
            current_setting('linkpulse.bootstrap_password'));
          EXECUTE format(
            'GRANT CONNECT ON DATABASE %I TO linkpulse_app',
            current_database());
        END
        $role$;

        GRANT USAGE ON SCHEMA public TO linkpulse_app;
        GRANT USAGE ON SCHEMA linkpulse TO linkpulse_app;
        GRANT SELECT, INSERT, UPDATE, DELETE ON ALL TABLES IN SCHEMA public TO linkpulse_app;
        GRANT USAGE, SELECT ON ALL SEQUENCES IN SCHEMA public TO linkpulse_app;
        ALTER DEFAULT PRIVILEGES IN SCHEMA public
          GRANT SELECT, INSERT, UPDATE, DELETE ON TABLES TO linkpulse_app;
        ALTER DEFAULT PRIVILEGES IN SCHEMA public
          GRANT USAGE, SELECT ON SEQUENCES TO linkpulse_app;
        REVOKE EXECUTE ON ALL ROUTINES IN SCHEMA public FROM PUBLIC;
        REVOKE EXECUTE ON ALL ROUTINES IN SCHEMA linkpulse FROM PUBLIC;
        REVOKE EXECUTE ON ALL ROUTINES IN SCHEMA public FROM linkpulse_app;
        GRANT EXECUTE ON ALL ROUTINES IN SCHEMA linkpulse TO linkpulse_app;
        ALTER DEFAULT PRIVILEGES IN SCHEMA linkpulse
          REVOKE EXECUTE ON ROUTINES FROM PUBLIC;
        ALTER DEFAULT PRIVILEGES IN SCHEMA linkpulse
          GRANT EXECUTE ON ROUTINES TO linkpulse_app;
        REVOKE ALL ON TABLE "__EFMigrationsHistory" FROM linkpulse_app;
        """;
}
