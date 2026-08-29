using FluentValidation;
using LinkPulse.Server.Data;
using LinkPulse.Server.Dtos;
using LinkPulse.Server.Endpoints;
using LinkPulse.Server.Infrastructure;
using LinkPulse.Server.Models;
using LinkPulse.Server.OpenApi;
using LinkPulse.Server.Security;
using LinkPulse.Server.Services;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.EntityFrameworkCore;
using System.Threading.RateLimiting;

var builder = WebApplication.CreateBuilder(args);

builder.WebHost.ConfigureKestrel(options =>
    options.Limits.MaxRequestBodySize = RequestHardeningMiddleware.MaximumRequestBodySize);

// Configuração do Aspire e Redis
builder.AddServiceDefaults();
if (!builder.Environment.IsEnvironment("Testing"))
{
    builder.AddRedisClient("cache");
}

string databaseProvider = builder.Configuration["Database:Provider"] ?? "Sqlite";
bool usePostgres = databaseProvider.Equals("PostgreSQL", StringComparison.OrdinalIgnoreCase);
builder.Services.AddHttpContextAccessor();
builder.Services.AddSingleton<PostgresRlsConnectionInterceptor>();

// SQLite continua disponível para execução isolada; o AppHost usa PostgreSQL com RLS.
if (builder.Environment.IsEnvironment("Testing"))
{
    builder.Services.AddDbContext<LinkPulseDbContext>(options =>
        options.UseSqlite("Data Source=:memory:"));
}
else
{
    builder.Services.AddDbContext<LinkPulseDbContext>((services, options) =>
    {
        if (usePostgres)
        {
            string connectionString = builder.Configuration.GetConnectionString("linkpulse")
                ?? builder.Configuration.GetConnectionString("DefaultConnection")
                ?? throw new InvalidOperationException("Configure a connection string PostgreSQL 'linkpulse'.");
            options.UseNpgsql(connectionString)
                .AddInterceptors(services.GetRequiredService<PostgresRlsConnectionInterceptor>());
        }
        else
        {
            options.UseSqlite(builder.Configuration.GetConnectionString("DefaultConnection") ?? "Data Source=linkpulse.db");
        }
    });
}

builder.Services.AddHealthChecks()
    .AddDbContextCheck<LinkPulseDbContext>("database", tags: ["ready"]);

// Registro assíncrono de cliques via Channel<T> e BackgroundService
builder.Services.AddSingleton<ClickQueue>();
builder.Services.AddHostedService<ClickProcessorBackgroundService>();
if (!builder.Environment.IsEnvironment("Testing"))
    builder.Services.AddHostedService<AnalyticsRetentionService>();
builder.Services.AddSingleton<LinkCache>();
if (!builder.Environment.IsEnvironment("Testing") && !usePostgres &&
    builder.Configuration.GetValue<bool?>("Backup:Enabled") is not false)
{
    builder.Services.AddHostedService<SqliteBackupService>();
}

// Sessão anônima automática, protegida e validada exclusivamente no servidor.
var dataProtection = builder.Services.AddDataProtection()
    .SetApplicationName("LinkPulse");
string? dataProtectionKeysPath = builder.Configuration["DataProtection:KeysPath"];
if (string.IsNullOrWhiteSpace(dataProtectionKeysPath) && builder.Environment.IsDevelopment())
    dataProtectionKeysPath = ".linkpulse/data-protection-keys";
else if (string.IsNullOrWhiteSpace(dataProtectionKeysPath) && builder.Environment.IsEnvironment("Testing"))
    dataProtectionKeysPath = Path.Combine(Path.GetTempPath(), "LinkPulse.Tests", "data-protection-keys");

if (!string.IsNullOrWhiteSpace(dataProtectionKeysPath))
{
    string fullKeysPath = Path.GetFullPath(dataProtectionKeysPath, builder.Environment.ContentRootPath);
    Directory.CreateDirectory(fullKeysPath);
    dataProtection.PersistKeysToFileSystem(new DirectoryInfo(fullKeysPath));
}
else if (builder.Environment.IsProduction() || builder.Environment.IsStaging())
{
    throw new InvalidOperationException(
        "Configure DataProtection:KeysPath em ambientes publicados para preservar e revogar sessões corretamente.");
}

builder.Services.AddAnonymousSessionSecurity(builder.Environment);
builder.Services.AddSingleton<IPasswordHasher<Account>, PasswordHasher<Account>>();
builder.Services.AddSingleton<AccountCredentialTimingService>();

// Documentação OpenAPI / Swagger
builder.Services.AddOpenApiDocumentation(builder.Configuration);

// Validação de DTOs de entrada via FluentValidation
builder.Services.AddValidatorsFromAssemblyContaining<CreateLinkRequestValidator>();
builder.Services.AddExceptionHandler<BadRequestExceptionHandler>();
builder.Services.AddProblemDetails();

// CORS restrito à origem do frontend
builder.Services.AddCors(options =>
{
    options.AddPolicy("FrontendCorsPolicy", policy =>
    {
        var configuredOrigins = builder.Configuration["AllowedFrontendOrigins"]?.Split(
            ',',
            StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        if (configuredOrigins is { Length: > 0 })
        {
            if ((builder.Environment.IsProduction() || builder.Environment.IsStaging()) &&
                configuredOrigins.Any(IsLoopbackOrigin))
            {
                throw new InvalidOperationException("AllowedFrontendOrigins não pode usar localhost em ambientes publicados.");
            }

            policy.WithOrigins(configuredOrigins)
                  .AllowAnyHeader()
                  .AllowAnyMethod()
                  .AllowCredentials();
        }
        else
        {
            if (!builder.Environment.IsDevelopment())
                throw new InvalidOperationException("AllowedFrontendOrigins deve ser configurado em ambientes publicados.");

            policy.SetIsOriginAllowed(_ => true)
                .AllowAnyHeader()
                .AllowAnyMethod();
        }
    });
});

builder.Services.Configure<ForwardedHeadersOptions>(options =>
{
    options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
});
builder.Services.AddHsts(options =>
{
    options.MaxAge = TimeSpan.FromDays(365);
    options.IncludeSubDomains = true;
});

// Rate limiting nativo (com limite generoso de 1000 req/min em Development para facilitar testes)
builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.AddPolicy("SessionPolicy", httpContext =>
        RateLimitPartition.GetFixedWindowLimiter(
            partitionKey: httpContext.Connection.RemoteIpAddress?.ToString() ?? "anonymous",
            factory: _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = builder.Environment.IsDevelopment() ? 30 : 10,
                Window = TimeSpan.FromMinutes(1),
                QueueLimit = 0
            }));

    options.AddPolicy("AccountPolicy", httpContext =>
        RateLimitPartition.GetFixedWindowLimiter(
            partitionKey: httpContext.Connection.RemoteIpAddress?.ToString() ?? "anonymous",
            factory: _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = builder.Environment.IsDevelopment() ? 30 : 5,
                Window = TimeSpan.FromMinutes(1),
                QueueLimit = 0
            }));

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

app.UseForwardedHeaders();
app.UseCors("FrontendCorsPolicy");
app.UseExceptionHandler();

if (!app.Environment.IsDevelopment() && !app.Environment.IsEnvironment("Testing"))
{
    app.UseHsts();
    app.UseHttpsRedirection();
}

app.UseSecurityHeaders(policies => policies
    .AddContentTypeOptionsNoSniff()
    .AddFrameOptionsDeny()
    .AddReferrerPolicyStrictOriginWhenCrossOrigin());

app.UseOpenApiDocumentation();
app.UseAuthentication();
app.UseAuthorization();
app.UseAntiforgery();

if (!app.Environment.IsEnvironment("Testing"))
{
    using var scope = app.Services.CreateScope();
    var db = scope.ServiceProvider.GetRequiredService<LinkPulseDbContext>();
    if (usePostgres)
        await PostgresRlsInitializer.InitializeAsync(db);
    else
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

app.UseMiddleware<RequestHardeningMiddleware>();

app.MapDefaultEndpoints();
app.MapLinkEndpoints();
app.MapAuthEndpoints();
app.MapLinkEndpointsV1();
app.MapPrivacyEndpoints();

app.UseFileServer();
app.MapFallbackToFile("/legal/{*path:nonfile}", "index.html");

app.Run();

static bool IsLoopbackOrigin(string origin) =>
    Uri.TryCreate(origin, UriKind.Absolute, out var uri) && uri.IsLoopback;
