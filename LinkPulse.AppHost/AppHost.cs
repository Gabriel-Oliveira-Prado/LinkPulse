var builder = DistributedApplication.CreateBuilder(args);

var cache = builder.AddRedis("cache");
var postgres = builder.AddPostgres("postgres")
    .WithDataVolume();
var database = postgres.AddDatabase("linkpulse");

var server = builder.AddProject<Projects.LinkPulse_Server>("server")
    .WithEndpoint("http", endpoint =>
    {
        endpoint.Port = null;
        endpoint.IsExternal = false;
    })
    .WithReference(cache)
    .WithReference(database)
    .WithEnvironment("Database__Provider", "PostgreSQL")
    .WaitFor(cache)
    .WaitFor(database)
    .WithHttpHealthCheck("/health");

var webfrontend = builder.AddViteApp("webfrontend", "../frontend")
    .WithHttpEndpoint(port: 5180)
    .WithReference(server)
    .WaitFor(server);

server.PublishWithContainerFiles(webfrontend, "wwwroot");

builder.Build().Run();
