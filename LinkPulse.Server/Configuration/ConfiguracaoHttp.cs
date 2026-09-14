using FluentValidation;
using LinkPulse.Server.Endpoints;
using LinkPulse.Server.Infrastructure;
using LinkPulse.Server.OpenApi;
using LinkPulse.Server.Security;
using LinkPulse.Server.Validation;
using Microsoft.AspNetCore.HttpLogging;
using Microsoft.AspNetCore.HostFiltering;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.ResponseCompression;
using System.IO.Compression;

namespace LinkPulse.Server.Configuration;

/// <summary>
/// Configura a API HTTP, CORS, logs, compressão e respostas de erro.
/// </summary>
public static class ConfiguracaoHttp
{
    private const string PoliticaCorsFrontend = "FrontendCorsPolicy";

    public static WebApplicationBuilder AdicionarHttp(this WebApplicationBuilder builder)
    {
        builder.WebHost.ConfigureKestrel(options =>
        {
            options.AddServerHeader = false;
            options.Limits.MaxRequestBodySize = RequestHardeningMiddleware.TamanhoMaximoCorpoRequisicao;
        });
        ConfigurarHosts(builder);

        builder.Services.AdicionarDocumentacaoOpenApi(builder.Configuration);

        // A aplicação possui controllers de API, mas não usa Views nem Razor.
        builder.Services.AddControllers(options =>
            options.Filters.AddService<FiltroAntifalsificacao>());

        ConfigurarErrosDeValidacao(builder.Services);
        builder.Services.AddValidatorsFromAssemblyContaining<ValidadorCriarLink>();
        builder.Services.AddExceptionHandler<BadRequestExceptionHandler>();
        builder.Services.AddExceptionHandler<DomainExceptionHandler>();
        builder.Services.AddExceptionHandler<GlobalExceptionHandler>();
        builder.Services.AddProblemDetails();

        ConfigurarCompressao(builder.Services);
        ConfigurarLogsHttp(builder.Services);
        ConfigurarCors(builder);

        builder.Services.Configure<ForwardedHeadersOptions>(options =>
        {
            options.ForwardedHeaders = ForwardedHeaders.XForwardedFor |
                                       ForwardedHeaders.XForwardedProto;
        });

        return builder;
    }

    public static WebApplication UsarHttp(this WebApplication app)
    {
        // Deve vir antes dos demais middlewares para que IP e protocolo representem
        // o cliente original quando a aplicação estiver atrás de um proxy.
        app.UseForwardedHeaders();
        app.UseExceptionHandler();
        app.UseHttpLogging();
        app.UseResponseCompression();
        app.UseCors(PoliticaCorsFrontend);
        return app;
    }

    public static WebApplication UsarPaginasErro(this WebApplication app)
    {
        app.UseStatusCodePages(async statusCodeContext =>
        {
            var httpContext = statusCodeContext.HttpContext;
            if (httpContext.Response.StatusCode != StatusCodes.Status404NotFound)
                return;

            if (httpContext.Request.Path.StartsWithSegments("/api"))
            {
                httpContext.Response.ContentType = "application/problem+json";
                await httpContext.Response.WriteAsJsonAsync(new
                {
                    status = 404,
                    title = "Recurso não encontrado",
                    detail = $"Não existe um endpoint em '{httpContext.Request.Path}'."
                });
                return;
            }

            httpContext.Response.ContentType = "text/html; charset=utf-8";
            await httpContext.Response.WriteAsync(
                PaginasErro.PaginaNaoEncontrada(
                    httpContext.Request.Path,
                    PaginasErro.ObterUrlInicial(app.Configuration)));
        });

        // Mantém caminhos sensíveis ocultos e limita requisições antes dos endpoints.
        app.UseMiddleware<RequestHardeningMiddleware>();
        return app;
    }

    private static void ConfigurarErrosDeValidacao(IServiceCollection services)
    {
        services.Configure<ApiBehaviorOptions>(options =>
        {
            // Evita devolver detalhes internos do .NET quando o JSON é inválido.
            options.InvalidModelStateResponseFactory = _ => new BadRequestObjectResult(new ProblemDetails
            {
                Status = StatusCodes.Status400BadRequest,
                Title = "Requisição inválida",
                Detail = "O corpo da requisição não possui o formato esperado."
            });
        });
    }

    private static void ConfigurarCompressao(IServiceCollection services)
    {
        services.AddResponseCompression(options =>
        {
            options.EnableForHttps = true;
            options.Providers.Add<BrotliCompressionProvider>();
            options.Providers.Add<GzipCompressionProvider>();
        });
        services.Configure<BrotliCompressionProviderOptions>(options =>
            options.Level = CompressionLevel.Fastest);
        services.Configure<GzipCompressionProviderOptions>(options =>
            options.Level = CompressionLevel.Fastest);
    }

    private static void ConfigurarLogsHttp(IServiceCollection services)
    {
        services.AddHttpLogging(options =>
        {
            options.LoggingFields = HttpLoggingFields.RequestMethod |
                                    HttpLoggingFields.RequestPath |
                                    HttpLoggingFields.ResponseStatusCode |
                                    HttpLoggingFields.Duration;
            options.CombineLogs = true;
        });
    }

    private static void ConfigurarCors(WebApplicationBuilder builder)
    {
        builder.Services.AddCors(options =>
        {
            options.AddPolicy(PoliticaCorsFrontend, policy =>
            {
                string[]? origens = builder.Configuration["AllowedFrontendOrigins"]?.Split(
                    ',',
                    StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

                if (origens is { Length: > 0 })
                {
                    if ((builder.Environment.IsProduction() || builder.Environment.IsStaging()) &&
                        origens.Any(OrigemLocal))
                    {
                        throw new InvalidOperationException(
                            "AllowedFrontendOrigins não pode usar localhost em ambientes publicados.");
                    }

                    policy.WithOrigins(origens)
                        .AllowAnyHeader()
                        .AllowAnyMethod()
                        .AllowCredentials();
                    return;
                }

                if (!builder.Environment.IsDevelopment())
                {
                    throw new InvalidOperationException(
                        "AllowedFrontendOrigins deve ser configurado em ambientes publicados.");
                }

                policy.SetIsOriginAllowed(_ => true)
                    .AllowAnyHeader()
                    .AllowAnyMethod();
            });
        });
    }

    private static bool OrigemLocal(string origem) =>
        Uri.TryCreate(origem, UriKind.Absolute, out var uri) && uri.IsLoopback;

    private static void ConfigurarHosts(WebApplicationBuilder builder)
    {
        string[] hosts = (builder.Configuration["AllowedHosts"] ?? "").Split(
            ';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

        if (hosts.Length == 0 || hosts.Any(host =>
                host.Contains('*') || Uri.CheckHostName(host.Trim('[', ']')) == UriHostNameType.Unknown))
        {
            throw new InvalidOperationException(
                "AllowedHosts deve listar hosts explícitos, sem protocolo, porta ou curingas, separados por ponto e vírgula.");
        }

        builder.Services.PostConfigure<HostFilteringOptions>(options =>
        {
            options.AllowedHosts = hosts;
            options.AllowEmptyHosts = false;
            options.IncludeFailureMessage = false;
        });
    }
}
