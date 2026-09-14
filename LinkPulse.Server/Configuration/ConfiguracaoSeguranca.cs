using LinkPulse.Server.Models;
using LinkPulse.Server.OpenApi;
using LinkPulse.Server.Security;
using LinkPulse.Server.Services;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.RateLimiting;
using System.Threading.RateLimiting;

namespace LinkPulse.Server.Configuration;

/// <summary>
/// Configura cookies, antiforgery, proteção de dados e limites de requisições.
/// </summary>
public static class ConfiguracaoSeguranca
{
    public static WebApplicationBuilder AdicionarSeguranca(this WebApplicationBuilder builder)
    {
        ConfigurarProtecaoDados(builder);

        builder.Services.AdicionarSegurancaSessaoAnonima(builder.Environment);
        builder.Services.AddSingleton<IPasswordHasher<Usuario>, PasswordHasher<Usuario>>();
        builder.Services.AddSingleton<VerificadorTempoCredencial>();
        builder.Services.AddSingleton<GerenciadorTokenRedefinicaoSenha>();
        builder.Services.AdicionarEmailAutenticacao(builder.Configuration);

        builder.Services.AddHsts(options =>
        {
            options.MaxAge = TimeSpan.FromDays(365);
            options.IncludeSubDomains = true;
        });

        builder.AdicionarLimitesRequisicao();
        return builder;
    }

    public static WebApplication UsarSeguranca(this WebApplication app)
    {
        app.UsarCabecalhosSeguranca();

        if (!app.Environment.IsDevelopment() && !app.Environment.IsEnvironment("Testing"))
        {
            app.UseHsts();
            app.UseHttpsRedirection();
        }

        app.UsarDocumentacaoOpenApi();
        app.UseAuthentication();
        app.UseAuthorization();
        app.UseAntiforgery();

        if (!app.Environment.IsEnvironment("Testing"))
            app.UseRateLimiter();

        return app;
    }

    public static WebApplication UsarCabecalhosSeguranca(this WebApplication app)
    {
        // Apenas o Swagger local usa um script inline de inicialização.
        app.UseWhen(context => app.Environment.IsDevelopment() &&
            context.Request.Path.StartsWithSegments("/swagger"), branch =>
            branch.UseSecurityHeaders(policies => AdicionarCabecalhos(policies, swaggerLocal: true)));
        app.UseWhen(context => !app.Environment.IsDevelopment() ||
            !context.Request.Path.StartsWithSegments("/swagger"), branch =>
            branch.UseSecurityHeaders(policies => AdicionarCabecalhos(policies, swaggerLocal: false)));
        return app;
    }

    private static void AdicionarCabecalhos(HeaderPolicyCollection policies, bool swaggerLocal)
    {
        string scripts = swaggerLocal ? "'self' 'unsafe-inline'" : "'self'";
        // React, os gráficos e SweetAlert usam estilos inline; scripts continuam restritos.
        string csp = $"default-src 'none'; script-src {scripts}; script-src-attr 'none'; " +
            "style-src 'self' 'unsafe-inline'; img-src 'self' data: blob:; font-src 'self'; " +
            "connect-src 'self'; object-src 'none'; base-uri 'none'; form-action 'self'; " +
            "frame-ancestors 'none'; frame-src 'none'";
        policies
            .AddContentTypeOptionsNoSniff()
            .AddFrameOptionsDeny()
            .AddReferrerPolicyStrictOriginWhenCrossOrigin()
            .AddCustomHeader("Content-Security-Policy", csp)
            .AddCustomHeader("Permissions-Policy",
                "camera=(), microphone=(), geolocation=(), payment=(), usb=(), display-capture=()");
    }

    private static void ConfigurarProtecaoDados(WebApplicationBuilder builder)
    {
        var protecaoDados = builder.Services.AddDataProtection()
            .SetApplicationName("LinkPulse");

        string? caminhoChaves = builder.Configuration["DataProtection:KeysPath"];
        if (string.IsNullOrWhiteSpace(caminhoChaves) && builder.Environment.IsDevelopment())
            caminhoChaves = ".linkpulse/data-protection-keys";
        else if (string.IsNullOrWhiteSpace(caminhoChaves) && builder.Environment.IsEnvironment("Testing"))
            caminhoChaves = Path.Combine(Path.GetTempPath(), "LinkPulse.Tests", "data-protection-keys");

        if (!string.IsNullOrWhiteSpace(caminhoChaves))
        {
            string caminhoCompleto = Path.GetFullPath(caminhoChaves, builder.Environment.ContentRootPath);
            Directory.CreateDirectory(caminhoCompleto);
            protecaoDados.PersistKeysToFileSystem(new DirectoryInfo(caminhoCompleto));
            return;
        }

        if (builder.Environment.IsProduction() || builder.Environment.IsStaging())
        {
            throw new InvalidOperationException(
                "Configure DataProtection:KeysPath em ambientes publicados para preservar e revogar sessões corretamente.");
        }
    }

    public static WebApplicationBuilder AdicionarLimitesRequisicao(this WebApplicationBuilder builder)
    {
        builder.Services.AddRateLimiter(options =>
        {
            options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
            AdicionarLimite(options, "SessionPolicy", builder.Environment.IsDevelopment() ? 30 : 10);
            AdicionarLimite(options, "AccountPolicy", builder.Environment.IsDevelopment() ? 30 : 5);
            AdicionarLimite(options, "LinkCreationPolicy", builder.Environment.IsDevelopment() ? 1000 : 10);
            AdicionarLimite(options, "ApiManagementPolicy", builder.Environment.IsDevelopment() ? 1000 : 30);
        });
        return builder;
    }

    private static void AdicionarLimite(
        RateLimiterOptions options,
        string nomePolitica,
        int limitePorMinuto)
    {
        options.AddPolicy(nomePolitica, httpContext =>
            RateLimitPartition.GetFixedWindowLimiter(
                partitionKey: httpContext.Connection.RemoteIpAddress?.ToString() ?? "anonymous",
                factory: _ => new FixedWindowRateLimiterOptions
                {
                    PermitLimit = limitePorMinuto,
                    Window = TimeSpan.FromMinutes(1),
                    QueueLimit = 0
                }));
    }
}
