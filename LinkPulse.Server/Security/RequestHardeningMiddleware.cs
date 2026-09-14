using Microsoft.AspNetCore.Diagnostics;

namespace LinkPulse.Server.Security;

/* Bloqueia caminhos sensíveis e corpos grandes antes do roteamento. */
public sealed class RequestHardeningMiddleware(RequestDelegate next)
{
    public const long TamanhoMaximoCorpoRequisicao = 64 * 1024;

    private static readonly HashSet<string> DiretoriosSensiveis = new(StringComparer.OrdinalIgnoreCase)
    {
        ".git", ".svn", ".hg", ".idea", ".vscode", ".vs", ".linkpulse",
        "bin", "obj", "node_modules", "secrets", "private", "backup", "backups",
        "src", "@vite", "@fs", "@id", "@react-refresh"
    };

    private static readonly HashSet<string> ArquivosSensiveis = new(StringComparer.OrdinalIgnoreCase)
    {
        "aspire.config.json", "directory.build.props", "directory.build.targets",
        "global.json", "web.config", "secrets.json", ".npmrc", ".yarnrc.yml",
        "package.json", "package-lock.json", "yarn.lock", "pnpm-lock.yaml",
        "vite.config.js", "vite.config.test.js", "eslint.config.js"
    };

    private static readonly string[] ExtensoesSensiveis =
    [
        ".db", ".db-wal", ".db-shm", ".db-journal", ".pem", ".key", ".pfx",
        ".p12", ".cer", ".der", ".snk", ".map", ".cs", ".csproj", ".jsx", ".tsx"
    ];

    public async Task InvokeAsync(HttpContext context)
    {
        if (CaminhoSensivel(context.Request.Path.Value))
        {
            DesativarPaginasStatus(context);
            context.Response.StatusCode = StatusCodes.Status404NotFound;
            context.Response.Headers.CacheControl = "no-store";
            context.Response.ContentLength = 0;
            return;
        }

        if (CorpoMuitoGrande(context.Request))
        {
            DesativarPaginasStatus(context);
            context.Response.StatusCode = StatusCodes.Status413PayloadTooLarge;
            context.Response.ContentType = "application/problem+json";
            context.Response.Headers.CacheControl = "no-store";
            await context.Response.WriteAsJsonAsync(new
            {
                status = StatusCodes.Status413PayloadTooLarge,
                title = "Corpo da requisição muito grande",
                detail = $"O limite aceito é de {TamanhoMaximoCorpoRequisicao / 1024} KB."
            }, context.RequestAborted);
            return;
        }

        await next(context);
    }

    public static bool CaminhoSensivel(string? caminhoOriginal)
    {
        if (string.IsNullOrEmpty(caminhoOriginal))
            return false;

        string caminhoDecodificado = caminhoOriginal;
        try
        {
            /* Duas passagens cobrem tentativas de dupla codificação. */
            for (int passagem = 0; passagem < 2; passagem++)
            {
                string proximo = Uri.UnescapeDataString(caminhoDecodificado);
                if (proximo == caminhoDecodificado)
                    break;
                caminhoDecodificado = proximo;
            }
        }
        catch (UriFormatException)
        {
            return true;
        }

        string[] segmentos = caminhoDecodificado
            .Replace('\\', '/')
            .Split('/', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

        if (segmentos.Any(segmento =>
                segmento is "." or ".." || DiretoriosSensiveis.Contains(segmento)))
            return true;

        foreach (string segmento in segmentos)
        {
            string nomeArquivo = segmento.ToLowerInvariant();
            if (nomeArquivo == ".env" || nomeArquivo.StartsWith(".env.", StringComparison.Ordinal) ||
                ArquivosSensiveis.Contains(nomeArquivo) ||
                (nomeArquivo.StartsWith("appsettings", StringComparison.Ordinal) &&
                 nomeArquivo.EndsWith(".json", StringComparison.Ordinal)) ||
                ExtensoesSensiveis.Any(extensao => nomeArquivo.EndsWith(extensao, StringComparison.Ordinal)))
            {
                return true;
            }
        }

        return false;
    }

    private static bool CorpoMuitoGrande(HttpRequest requisicao) =>
        HttpMethods.IsPost(requisicao.Method) || HttpMethods.IsPut(requisicao.Method) ||
        HttpMethods.IsPatch(requisicao.Method) || HttpMethods.IsDelete(requisicao.Method)
            ? requisicao.ContentLength > TamanhoMaximoCorpoRequisicao
            : false;

    private static void DesativarPaginasStatus(HttpContext contexto)
    {
        var recurso = contexto.Features.Get<IStatusCodePagesFeature>();
        if (recurso is not null)
            recurso.Enabled = false;
    }
}
