using Microsoft.AspNetCore.Diagnostics;

namespace LinkPulse.Server.Security;

/// <summary>
/// Rejeita tentativas de acessar artefatos internos e limita corpos de requisição
/// antes que o roteamento, arquivos estáticos ou desserializadores sejam executados.
/// </summary>
public sealed class RequestHardeningMiddleware(RequestDelegate next)
{
    public const long MaximumRequestBodySize = 64 * 1024;

    private static readonly HashSet<string> SensitiveDirectories = new(StringComparer.OrdinalIgnoreCase)
    {
        ".git", ".svn", ".hg", ".idea", ".vscode", ".vs", ".linkpulse",
        "bin", "obj", "node_modules", "secrets", "private", "backup", "backups"
    };

    private static readonly HashSet<string> SensitiveFileNames = new(StringComparer.OrdinalIgnoreCase)
    {
        "aspire.config.json", "directory.build.props", "directory.build.targets",
        "global.json", "web.config", "secrets.json", ".npmrc", ".yarnrc.yml"
    };

    private static readonly string[] SensitiveExtensions =
    [
        ".db", ".db-wal", ".db-shm", ".db-journal", ".pem", ".key", ".pfx",
        ".p12", ".cer", ".der", ".snk"
    ];

    public async Task InvokeAsync(HttpContext context)
    {
        if (IsSensitivePath(context.Request.Path.Value))
        {
            DisableStatusCodePages(context);
            context.Response.StatusCode = StatusCodes.Status404NotFound;
            context.Response.Headers.CacheControl = "no-store";
            context.Response.ContentLength = 0;
            return;
        }

        if (HasOversizedBody(context.Request))
        {
            DisableStatusCodePages(context);
            context.Response.StatusCode = StatusCodes.Status413PayloadTooLarge;
            context.Response.ContentType = "application/problem+json";
            context.Response.Headers.CacheControl = "no-store";
            await context.Response.WriteAsJsonAsync(new
            {
                status = StatusCodes.Status413PayloadTooLarge,
                title = "Corpo da requisição muito grande",
                detail = $"O limite aceito é de {MaximumRequestBodySize / 1024} KB."
            }, context.RequestAborted);
            return;
        }

        await next(context);
    }

    public static bool IsSensitivePath(string? rawPath)
    {
        if (string.IsNullOrEmpty(rawPath))
            return false;

        string decoded = rawPath;
        try
        {
            // Duas passagens também cobrem tentativas de dupla codificação.
            for (int index = 0; index < 2; index++)
            {
                string next = Uri.UnescapeDataString(decoded);
                if (next == decoded)
                    break;
                decoded = next;
            }
        }
        catch (UriFormatException)
        {
            return true;
        }

        string[] segments = decoded
            .Replace('\\', '/')
            .Split('/', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

        if (segments.Any(segment => segment is "." or ".." || SensitiveDirectories.Contains(segment)))
            return true;

        foreach (string segment in segments)
        {
            string fileName = segment.ToLowerInvariant();
            if (fileName == ".env" || fileName.StartsWith(".env.", StringComparison.Ordinal) ||
                SensitiveFileNames.Contains(fileName) ||
                (fileName.StartsWith("appsettings", StringComparison.Ordinal) &&
                 fileName.EndsWith(".json", StringComparison.Ordinal)) ||
                SensitiveExtensions.Any(extension => fileName.EndsWith(extension, StringComparison.Ordinal)))
            {
                return true;
            }
        }

        return false;
    }

    private static bool HasOversizedBody(HttpRequest request) =>
        HttpMethods.IsPost(request.Method) || HttpMethods.IsPut(request.Method) ||
        HttpMethods.IsPatch(request.Method) || HttpMethods.IsDelete(request.Method)
            ? request.ContentLength > MaximumRequestBodySize
            : false;

    private static void DisableStatusCodePages(HttpContext context)
    {
        var feature = context.Features.Get<IStatusCodePagesFeature>();
        if (feature is not null)
            feature.Enabled = false;
    }
}
