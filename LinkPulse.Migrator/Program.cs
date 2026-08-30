using LinkPulse.Server.Data;
using LinkPulse.Server.Security;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;

var builder = Host.CreateApplicationBuilder(args);
string adminConnectionString = builder.Configuration.GetConnectionString("linkpulse")
    ?? throw new InvalidOperationException(
        "Configure a conexão administrativa 'linkpulse' para executar as migrations.");
string appRolePassword = builder.Configuration["Database:AppRolePassword"]
    ?? throw new InvalidOperationException(
        "Configure Database:AppRolePassword para provisionar a role limitada.");

var options = new DbContextOptionsBuilder<LinkPulseDbContext>()
    .UseNpgsql(
        adminConnectionString,
        npgsql => npgsql.MigrationsAssembly(typeof(LinkPulseDbContext).Assembly.FullName))
    .Options;

await using var db = new LinkPulseDbContext(options);
await db.Database.MigrateAsync();
await PostgresRlsInitializer.ProvisionRuntimeRoleAsync(db, appRolePassword);

Console.WriteLine("Migrations PostgreSQL e permissões RLS aplicadas com sucesso.");
