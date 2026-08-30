using LinkPulse.Server.Data;
using LinkPulse.Server.Services;
using Microsoft.Data.Sqlite;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using System.Collections.Concurrent;

namespace LinkPulse.Tests.Integration;

public sealed class LinkPulseWebFactory : WebApplicationFactory<Program>
{
    private readonly string _connectionString =
        $"Data Source=LinkPulseTests-{Guid.NewGuid():N};Mode=Memory;Cache=Shared;Default Timeout=10";
    private readonly SqliteConnection _keepAliveConnection;
    public TestAuthEmailSender EmailSender { get; } = new();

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
            /* SQLite em memória preserva traduções, constraints e cascatas nos testes. */
            services.RemoveAll<DbContextOptions<LinkPulseDbContext>>();
            services.RemoveAll<DbContextOptions>();
            services.RemoveAll<LinkPulseDbContext>();

            services.AddDbContext<LinkPulseDbContext>(options =>
                options.UseSqlite(_connectionString));

            services.RemoveAll(typeof(StackExchange.Redis.IConnectionMultiplexer));
            services.RemoveAll<IAuthEmailSender>();
            services.AddSingleton<IAuthEmailSender>(EmailSender);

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

public sealed class TestAuthEmailSender : IAuthEmailSender
{
    private readonly ConcurrentDictionary<string, string> _tokens = new(StringComparer.OrdinalIgnoreCase);

    public bool IsConfigured => true;

    public Task SendPasswordResetAsync(
        string email,
        string token,
        CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        _tokens[email] = token;
        return Task.CompletedTask;
    }

    public bool TryTakeToken(string email, out string token) =>
        _tokens.TryRemove(email, out token!);
}
