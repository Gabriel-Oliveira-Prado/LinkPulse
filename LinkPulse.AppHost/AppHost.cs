using Aspire.Hosting.ApplicationModel;

var builder = DistributedApplication.CreateBuilder(args);
const string runtimeRole = "linkpulse_app";

var cache = builder.AddRedis("cache");
if (builder.ExecutionContext.IsRunMode)
    cache.WithRedisInsight();

var appRolePassword = builder.AddParameter(
    "linkpulse-app-password",
    new GenerateParameterDefault
    {
        MinLength = 32,
        Lower = true,
        Upper = true,
        Numeric = true,
        Special = false,
        MinLower = 1,
        MinUpper = 1,
        MinNumeric = 1
    },
    secret: true,
    persist: true);
var servidorBanco = builder.AddPostgres("postgres")
    .WithDataVolume()
    .WithPgAdmin();
var database = servidorBanco.AddDatabase("linkpulse");
var runtimeDatabase = builder.AddConnectionString(
    "linkpulse-runtime",
    ReferenceExpression.Create(
        $"Host={servidorBanco.Resource.PrimaryEndpoint.Property(EndpointProperty.Host)};" +
        $"Port={servidorBanco.Resource.PrimaryEndpoint.Property(EndpointProperty.Port)};" +
        $"Database={database.Resource.DatabaseName};" +
        $"Username={runtimeRole};Password={appRolePassword}"));

var migrator = builder.AddProject<Projects.LinkPulse_Migrator>("migrator")
    .WithReference(database)
    .WithEnvironment("Database__AppRolePassword", appRolePassword)
    .WaitFor(database);

var server = builder.AddProject<Projects.LinkPulse_Server>("server")
    .WithEndpoint("http", endpoint =>
    {
        endpoint.Port = null;
        endpoint.IsExternal = false;
    })
    .WithReference(cache)
    .WithReference(runtimeDatabase)
    .WaitFor(cache)
    .WaitFor(database)
    .WaitForCompletion(migrator)
    .WithHttpHealthCheck("/health");

if (builder.ExecutionContext.IsRunMode)
{
    server.WithUrlForEndpoint("http", _ => new()
    {
        Url = "/swagger",
        DisplayText = "Swagger"
    });
}

if (!string.IsNullOrWhiteSpace(builder.Configuration["Parameters:resend-api-token"]))
{
    var resendApiToken = builder.AddParameter("resend-api-token", secret: true);
    server.WithEnvironment("Email__TokenApi", resendApiToken);
}

var webfrontend = builder.AddViteApp("webfrontend", "../frontend")
    .WithHttpEndpoint(port: 5180)
    .WithReference(server)
    .WaitFor(server);

if (builder.ExecutionContext.IsRunMode)
    server.WithEnvironment("Frontend__Url", webfrontend.GetEndpoint("http"));

server.PublishWithContainerFiles(webfrontend, "wwwroot");

builder.Build().Run();
