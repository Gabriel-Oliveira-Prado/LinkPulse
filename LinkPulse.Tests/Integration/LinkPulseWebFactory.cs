using LinkPulse.Server.Data;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace LinkPulse.Tests.Integration;

/// <summary>
/// Factory de testes de integração para o LinkPulse.Server.
/// </summary>
public sealed class LinkPulseWebFactory : WebApplicationFactory<Program>
{
    private readonly string _dbName = $"LinkPulse_Test_{Guid.NewGuid()}";

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");

        builder.ConfigureServices(services =>
        {
            // Substitui o banco de dados por um DbContext isolado por teste
            services.RemoveAll<DbContextOptions<LinkPulseDbContext>>();
            services.RemoveAll<DbContextOptions>();
            services.RemoveAll<LinkPulseDbContext>();

            services.AddDbContext<LinkPulseDbContext>(options =>
                options.UseInMemoryDatabase(_dbName));

            // Remove Redis para permitir fallback nos endpoints
            services.RemoveAll(typeof(StackExchange.Redis.IConnectionMultiplexer));

            // Configura API Key de teste
            services.PostConfigure<LinkPulse.Server.Middleware.ApiKeyOptions>(options =>
            {
                options.ValidKeys = ["test-api-key-integration"];
            });

            var sp = services.BuildServiceProvider();
            using var scope = sp.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<LinkPulseDbContext>();
            db.Database.EnsureCreated();
        });
    }
}
