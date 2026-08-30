using LinkPulse.Server.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

namespace LinkPulse.Server.Security;

public static class PostgresRlsInitializer
{
    public const string RuntimeRole = "linkpulse_app";

    public static async Task ProvisionRuntimeRoleAsync(
        LinkPulseDbContext db,
        string appRolePassword,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(appRolePassword) || appRolePassword.Length < 24)
        {
            throw new InvalidOperationException(
                "Database:AppRolePassword deve possuir pelo menos 24 caracteres.");
        }

        await db.Database.OpenConnectionAsync(cancellationToken);
        try
        {
            await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
            await using (var passwordCommand = db.Database.GetDbConnection().CreateCommand())
            {
                passwordCommand.Transaction = transaction.GetDbTransaction();
                passwordCommand.CommandText =
                    "SELECT set_config('linkpulse.bootstrap_password', @password, true);";
                var parameter = passwordCommand.CreateParameter();
                parameter.ParameterName = "password";
                parameter.Value = appRolePassword;
                passwordCommand.Parameters.Add(parameter);
                await passwordCommand.ExecuteNonQueryAsync(cancellationToken);
            }

            await db.Database.ExecuteSqlRawAsync(RuntimeRoleSql, cancellationToken);
            await transaction.CommitAsync(cancellationToken);
        }
        finally
        {
            await db.Database.CloseConnectionAsync();
        }
    }

    private const string RuntimeRoleSql = """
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
        GRANT SELECT, INSERT, UPDATE, DELETE ON ALL TABLES IN SCHEMA public TO linkpulse_app;
        GRANT USAGE, SELECT ON ALL SEQUENCES IN SCHEMA public TO linkpulse_app;
        ALTER DEFAULT PRIVILEGES IN SCHEMA public
          GRANT SELECT, INSERT, UPDATE, DELETE ON TABLES TO linkpulse_app;
        ALTER DEFAULT PRIVILEGES IN SCHEMA public
          GRANT USAGE, SELECT ON SEQUENCES TO linkpulse_app;
        REVOKE ALL ON TABLE "__EFMigrationsHistory" FROM linkpulse_app;
        """;
}
