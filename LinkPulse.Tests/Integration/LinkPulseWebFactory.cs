using LinkPulse.Server.Data;
using Microsoft.Data.Sqlite;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace LinkPulse.Tests.Integration;

/// <summary>
/// Factory de testes de integração para o LinkPulse.Server.
/// </summary>
public sealed class LinkPulseWebFactory : WebApplicationFactory<Program>
{
    private readonly string _connectionString =
        $"Data Source=LinkPulseTests-{Guid.NewGuid():N};Mode=Memory;Cache=Shared;Default Timeout=10";
    private readonly SqliteConnection _keepAliveConnection;

    public LinkPulseWebFactory()
    {
        _keepAliveConnection = new SqliteConnection(_connectionString);
        _keepAliveConnection.Open();
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.UseSetting("CustomDomains:Allowed:0", "go.example.test");
        builder.ConfigureLogging(logging => logging.ClearProviders());

        builder.ConfigureServices(services =>
        {
            // SQLite em memória mantém as traduções, constraints e cascades do provider real.
            services.RemoveAll<DbContextOptions<LinkPulseDbContext>>();
            services.RemoveAll<DbContextOptions>();
            services.RemoveAll<LinkPulseDbContext>();

            services.AddDbContext<LinkPulseDbContext>(options =>
                options.UseSqlite(_connectionString));

            // Remove Redis para permitir fallback nos endpoints
            services.RemoveAll(typeof(StackExchange.Redis.IConnectionMultiplexer));

        });
    }

    protected override IHost CreateHost(IHostBuilder builder)
    {
        var host = base.CreateHost(builder);
        using var scope = host.Services.CreateScope();
        scope.ServiceProvider.GetRequiredService<LinkPulseDbContext>().Database.EnsureCreated();
        return host;
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        if (disposing)
            _keepAliveConnection.Dispose();
    }
}
