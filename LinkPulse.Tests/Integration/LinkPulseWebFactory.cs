using LinkPulse.Server.Data;
using Microsoft.Data.Sqlite;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;

namespace LinkPulse.Tests.Integration;

/// <summary>
/// Factory de testes de integração para o LinkPulse.Server.
/// </summary>
public sealed class LinkPulseWebFactory : WebApplicationFactory<Program>
{
    private readonly SqliteConnection _connection = CreateOpenConnection();

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");

        builder.ConfigureServices(services =>
        {
            // SQLite em memória mantém as traduções, constraints e cascades do provider real.
            services.RemoveAll<DbContextOptions<LinkPulseDbContext>>();
            services.RemoveAll<DbContextOptions>();
            services.RemoveAll<LinkPulseDbContext>();

            services.AddDbContext<LinkPulseDbContext>(options =>
                options.UseSqlite(_connection));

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
            _connection.Dispose();
    }

    private static SqliteConnection CreateOpenConnection()
    {
        var connection = new SqliteConnection("Data Source=:memory:");
        connection.Open();
        return connection;
    }
}
