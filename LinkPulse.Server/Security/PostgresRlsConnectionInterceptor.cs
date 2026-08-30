using Microsoft.EntityFrameworkCore.Diagnostics;
using System.Data.Common;
using System.Security.Claims;

namespace LinkPulse.Server.Security;

public static class PostgresRlsScope
{
    public const string Proprietario = "proprietario";
    public const string Publico = "publico";
    public const string Interno = "interno";
    public const string Nenhum = "nenhum";

    public static (string Escopo, string IdProprietario) Resolver(HttpContext? contexto)
    {
        if (contexto is null)
            return (Interno, string.Empty);

        string idProprietario = contexto.User.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty;
        if (!string.IsNullOrWhiteSpace(idProprietario) &&
            contexto.Request.Path.StartsWithSegments("/api/v1"))
        {
            return (Proprietario, idProprietario);
        }

        if (!contexto.Request.Path.StartsWithSegments("/api"))
            return (Publico, string.Empty);

        return (Nenhum, string.Empty);
    }
}

/* Define um escopo obrigatório em cada abertura de conexão da aplicação. */
public sealed class PostgresRlsConnectionInterceptor(IHttpContextAccessor httpContextAccessor)
    : DbConnectionInterceptor
{
    public override async Task ConnectionOpenedAsync(
        DbConnection connection,
        ConnectionEndEventData eventData,
        CancellationToken cancellationToken = default)
    {
        var (escopo, idProprietario) = PostgresRlsScope.Resolver(httpContextAccessor.HttpContext);
        await using var command = connection.CreateCommand();
        command.CommandText = """
            SELECT
                set_config('linkpulse.escopo', @escopo, false),
                set_config('linkpulse.id_proprietario', @id_proprietario, false);
            """;

        var scopeParameter = command.CreateParameter();
        scopeParameter.ParameterName = "escopo";
        scopeParameter.Value = escopo;
        command.Parameters.Add(scopeParameter);

        var ownerParameter = command.CreateParameter();
        ownerParameter.ParameterName = "id_proprietario";
        ownerParameter.Value = idProprietario;
        command.Parameters.Add(ownerParameter);

        await command.ExecuteNonQueryAsync(cancellationToken);
    }
}
