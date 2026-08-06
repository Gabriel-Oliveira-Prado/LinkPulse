using Microsoft.Extensions.Options;

namespace LinkPulse.Server.Middleware;

/// <summary>
/// Middleware de autenticação via API Key.
/// Em ambiente de Desenvolvimento, requisições sem chave são liberadas automaticamente.
/// Em Staging/Produção, exige o header X-Api-Key com um valor válido.
/// </summary>
public sealed class ApiKeyMiddleware(RequestDelegate next, IOptions<ApiKeyOptions> options, IWebHostEnvironment env)
{
    private const string ApiKeyHeader = "X-Api-Key";

    // Prefixos de rota que NÃO requerem autenticação
    private static readonly string[] PublicPrefixes = ["/r", "/health", "/alive", "/swagger", "/favicon.ico"];

    public async Task InvokeAsync(HttpContext context)
    {
        // Rotas públicas passam sem verificação
        if (IsPublicRoute(context.Request.Path))
        {
            await next(context);
            return;
        }

        // Em ambiente de Desenvolvimento (Dev), permite requisições diretamente para facilitar os testes no navegador
        if (env.IsDevelopment())
        {
            await next(context);
            return;
        }

        // Valida presença do header em Staging / Production
        if (!context.Request.Headers.TryGetValue(ApiKeyHeader, out var providedKey))
        {
            context.Response.StatusCode = StatusCodes.Status401Unauthorized;
            context.Response.ContentType = "application/problem+json";
            await context.Response.WriteAsJsonAsync(new
            {
                status = 401,
                title = "Não autorizado",
                detail = $"O header '{ApiKeyHeader}' é obrigatório para acessar esta rota."
            });
            return;
        }

        // Valida valor da API Key contra a lista configurada
        var validKeys = options.Value.ValidKeys;
        if (validKeys is null || validKeys.Length == 0 || !validKeys.Contains(providedKey.ToString()))
        {
            context.Response.StatusCode = StatusCodes.Status403Forbidden;
            context.Response.ContentType = "application/problem+json";
            await context.Response.WriteAsJsonAsync(new
            {
                status = 403,
                title = "Proibido",
                detail = "A API Key fornecida é inválida ou não tem permissão para acessar este recurso."
            });
            return;
        }

        await next(context);
    }

    private static bool IsPublicRoute(PathString path)
    {
        if (path == "/" || path == "/index.html")
            return true;

        foreach (var prefix in PublicPrefixes)
        {
            if (path.StartsWithSegments(prefix, StringComparison.OrdinalIgnoreCase))
                return true;
        }
        return false;
    }
}

/// <summary>
/// Configurações de API Key, lidas de appsettings.json / variáveis de ambiente.
/// </summary>
public sealed class ApiKeyOptions
{
    public const string SectionName = "ApiKey";

    /// <summary>Lista de chaves válidas. Em produção, use variáveis de ambiente.</summary>
    public string[] ValidKeys { get; set; } = [];
}

/// <summary>
/// Extensão para registrar o middleware de forma fluente no Program.cs.
/// </summary>
public static class ApiKeyMiddlewareExtensions
{
    public static IServiceCollection AddApiKeyAuthentication(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        services.Configure<ApiKeyOptions>(configuration.GetSection(ApiKeyOptions.SectionName));
        return services;
    }

    public static IApplicationBuilder UseApiKeyAuthentication(this IApplicationBuilder app)
        => app.UseMiddleware<ApiKeyMiddleware>();
}
