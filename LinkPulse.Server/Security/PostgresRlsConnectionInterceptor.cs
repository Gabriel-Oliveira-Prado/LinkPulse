using System.Data.Common;
using System.Security.Claims;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace LinkPulse.Server.Security;

/// <summary>
/// Define o proprietário da requisição na sessão PostgreSQL. As policies RLS usam
/// esse valor como defesa adicional nas rotas administrativas de links.
/// </summary>
public sealed class PostgresRlsConnectionInterceptor(IHttpContextAccessor httpContextAccessor)
    : DbConnectionInterceptor
{
    public override async Task ConnectionOpenedAsync(
        DbConnection connection,
        ConnectionEndEventData eventData,
        CancellationToken cancellationToken = default)
    {
        var httpContext = httpContextAccessor.HttpContext;
        bool isManagementRequest = httpContext?.Request.Path.StartsWithSegments("/api/v1/links") == true;
        string ownerId = isManagementRequest && httpContext is not null
            ? httpContext.User.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty
            : string.Empty;

        await using var command = connection.CreateCommand();
        command.CommandText = "SELECT set_config('linkpulse.owner_id', @owner_id, false);";
        var parameter = command.CreateParameter();
        parameter.ParameterName = "owner_id";
        parameter.Value = ownerId;
        command.Parameters.Add(parameter);
        await command.ExecuteNonQueryAsync(cancellationToken);
    }
}
