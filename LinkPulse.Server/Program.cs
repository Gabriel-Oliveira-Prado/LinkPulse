using FluentValidation;
using LinkPulse.Server.Data;
using LinkPulse.Server.Dtos;
using LinkPulse.Server.Endpoints;
using LinkPulse.Server.Models;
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

// Configuração do banco de dados (Connection string via user-secrets em dev e env vars em prod)
// Em produção, definir a variável de ambiente: ConnectionStrings__DefaultConnection
builder.Services.AddDbContext<LinkPulseDbContext>(options =>
    options.UseSqlite(builder.Configuration.GetConnectionString("DefaultConnection") ?? "Data Source=linkpulse.db"));

// Registro assíncrono de cliques via Channel<T> e BackgroundService
builder.Services.AddSingleton<ClickQueue>();
builder.Services.AddHostedService<ClickProcessorBackgroundService>();

// Validação de DTOs de entrada via FluentValidation
builder.Services.AddValidatorsFromAssemblyContaining<CreateLinkRequestValidator>();
builder.Services.AddProblemDetails();

// CORS restrito à origem do frontend (lido das configurações/variáveis de ambiente)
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

// Rate limiting nativo para criação de links (10 requisições/minuto por IP) e gerenciamento de links (30 requisições/minuto por IP)
builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.AddPolicy("LinkCreationPolicy", httpContext =>
        RateLimitPartition.GetFixedWindowLimiter(
            partitionKey: httpContext.Connection.RemoteIpAddress?.ToString() ?? "anonymous",
            factory: _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = 10,
                Window = TimeSpan.FromMinutes(1),
                QueueLimit = 0
            }));

    options.AddPolicy("ApiManagementPolicy", httpContext =>
        RateLimitPartition.GetFixedWindowLimiter(
            partitionKey: httpContext.Connection.RemoteIpAddress?.ToString() ?? "anonymous",
            factory: _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = 30,
                Window = TimeSpan.FromMinutes(1),
                QueueLimit = 0
            }));
});

var app = builder.Build();

// CORS precisa ser o primeiro middleware a responder preflights e requisições
app.UseCors("FrontendCorsPolicy");

app.UseExceptionHandler();

if (!app.Environment.IsDevelopment())
{
    app.UseHttpsRedirection();
}

// Headers de segurança HTTP via NetEscapades (X-Content-Type-Options, X-Frame-Options, Referrer-Policy)
app.UseSecurityHeaders(policies => policies
    .AddContentTypeOptionsNoSniff()
    .AddFrameOptionsDeny()
    .AddReferrerPolicyStrictOriginWhenCrossOrigin());

using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<LinkPulseDbContext>();
    db.Database.Migrate();
}

app.UseRateLimiter();

// Qualquer rota não mapeada cai aqui: /api/* recebe JSON, o resto recebe a
// página HTML estilizada (ex.: alguém digitou a URL errado no navegador)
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

app.UseFileServer();

app.Run();
