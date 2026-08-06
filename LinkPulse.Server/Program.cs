using FluentValidation;
using LinkPulse.Server.Data;
using LinkPulse.Server.Dtos;
using LinkPulse.Server.Endpoints;
using LinkPulse.Server.Middleware;
using LinkPulse.Server.Models;
using LinkPulse.Server.OpenApi;
using LinkPulse.Server.Services;
using Microsoft.EntityFrameworkCore;
using System.Threading.RateLimiting;

var builder = WebApplication.CreateBuilder(args);

// Configuração do Aspire e Redis
builder.AddServiceDefaults();
builder.AddRedisClient("cache", settings =>
{
    settings.DisableHealthChecks = true;
});

// Configuração do banco de dados (Sqlite para dev/prod, InMemory para ambiente de testes)
if (builder.Environment.IsEnvironment("Testing"))
{
    builder.Services.AddDbContext<LinkPulseDbContext>(options =>
        options.UseInMemoryDatabase("LinkPulse_Test_Db"));
}
else
{
    builder.Services.AddDbContext<LinkPulseDbContext>(options =>
        options.UseSqlite(builder.Configuration.GetConnectionString("DefaultConnection") ?? "Data Source=linkpulse.db"));
}

// Registro assíncrono de cliques via Channel<T> e BackgroundService
builder.Services.AddSingleton<ClickQueue>();
builder.Services.AddHostedService<ClickProcessorBackgroundService>();

// Autenticação via API Key e documentação OpenAPI / Swagger
builder.Services.AddApiKeyAuthentication(builder.Configuration);
builder.Services.AddOpenApiDocumentation(builder.Configuration);

// Validação de DTOs de entrada via FluentValidation
builder.Services.AddValidatorsFromAssemblyContaining<CreateLinkRequestValidator>();
builder.Services.AddProblemDetails();

// CORS restrito à origem do frontend
builder.Services.AddCors(options =>
{
    options.AddPolicy("FrontendCorsPolicy", policy =>
    {
        var configuredOrigins = builder.Configuration["AllowedFrontendOrigins"]?.Split(',', StringSplitOptions.RemoveEmptyEntries);
        if (configuredOrigins is { Length: > 0 })
        {
            policy.WithOrigins(configuredOrigins)
                  .AllowAnyHeader()
                  .AllowAnyMethod();
        }
        else
        {
            policy.SetIsOriginAllowed(_ => true)
                  .AllowAnyHeader()
                  .AllowAnyMethod();
        }
    });
});

// Rate limiting nativo (com limite generoso de 1000 req/min em Development para facilitar testes)
builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.AddPolicy("LinkCreationPolicy", httpContext =>
        RateLimitPartition.GetFixedWindowLimiter(
            partitionKey: httpContext.Connection.RemoteIpAddress?.ToString() ?? "anonymous",
            factory: _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = builder.Environment.IsDevelopment() ? 1000 : 10,
                Window = TimeSpan.FromMinutes(1),
                QueueLimit = 0
            }));

    options.AddPolicy("ApiManagementPolicy", httpContext =>
        RateLimitPartition.GetFixedWindowLimiter(
            partitionKey: httpContext.Connection.RemoteIpAddress?.ToString() ?? "anonymous",
            factory: _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = builder.Environment.IsDevelopment() ? 1000 : 30,
                Window = TimeSpan.FromMinutes(1),
                QueueLimit = 0
            }));
});

var app = builder.Build();

app.UseCors("FrontendCorsPolicy");
app.UseExceptionHandler();

if (!app.Environment.IsDevelopment())
{
    app.UseHttpsRedirection();
}

app.UseSecurityHeaders(policies => policies
    .AddContentTypeOptionsNoSniff()
    .AddFrameOptionsDeny()
    .AddReferrerPolicyStrictOriginWhenCrossOrigin());

app.UseOpenApiDocumentation();
app.UseApiKeyAuthentication();

if (!app.Environment.IsEnvironment("Testing"))
{
    using var scope = app.Services.CreateScope();
    var db = scope.ServiceProvider.GetRequiredService<LinkPulseDbContext>();
    db.Database.Migrate();

    app.UseRateLimiter();
}

app.UseStatusCodePages(async statusCodeContext =>
{
    var httpContext = statusCodeContext.HttpContext;
    if (httpContext.Response.StatusCode == StatusCodes.Status404NotFound)
    {
        if (httpContext.Request.Path.StartsWithSegments("/api"))
        {
            httpContext.Response.ContentType = "application/problem+json";
            await httpContext.Response.WriteAsJsonAsync(new
            {
                status = 404,
                title = "Recurso não encontrado",
                detail = $"Não existe um endpoint em '{httpContext.Request.Path}'."
            });
        }
        else
        {
            httpContext.Response.ContentType = "text/html; charset=utf-8";
            await httpContext.Response.WriteAsync(ErrorPages.GenericNotFound(httpContext.Request.Path));
        }
    }
});

app.MapDefaultEndpoints();
app.MapLinkEndpoints();
app.MapLinkEndpointsV1();

app.UseFileServer();

app.Run();
