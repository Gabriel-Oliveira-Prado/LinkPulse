extern alias MigratorAssembly;

using LinkPulse.Server.Data;
using LinkPulse.Server.Configuration;
using LinkPulse.Server.Dtos;
using LinkPulse.Server.Security;
using LinkPulse.Server.Services;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Options;
using Npgsql;
using System.Collections.Concurrent;
using Testcontainers.PostgreSql;
using Xunit;

using InicializadorRlsBanco = MigratorAssembly::LinkPulse.Migrator.InicializadorRlsBanco;

namespace LinkPulse.Tests.Integration;

public sealed class LinkPulseWebFactory : WebApplicationFactory<Program>, IAsyncLifetime
{
    private readonly PostgreSqlContainer _banco = new PostgreSqlBuilder("postgres:18.3")
        .WithDatabase("linkpulse_testes")
        .WithUsername("postgres")
        .WithPassword("LinkPulse-Testes-Admin-2026")
        .Build();
    private string? _conexaoAdministrativa;
    private string? _conexaoAplicacao;

    public EmissorEmailAutenticacaoTeste EmissorEmail { get; } = new();

    async Task IAsyncLifetime.InitializeAsync()
    {
        await _banco.StartAsync();
        _conexaoAdministrativa = _banco.GetConnectionString();

        var options = new DbContextOptionsBuilder<LinkPulseDbContext>()
            .UseNpgsql(_conexaoAdministrativa)
            .Options;
        await using var db = new LinkPulseDbContext(options);
        await db.Database.MigrateAsync();

        const string senhaAplicacao = "LinkPulse-Testes-Role-2026-Segura";
        await InicializadorRlsBanco.ProvisionarPerfilAplicacao(db, senhaAplicacao);

        var conexao = new NpgsqlConnectionStringBuilder(_banco.GetConnectionString())
        {
            Username = InicializadorRlsBanco.PerfilAplicacao,
            Password = senhaAplicacao
        };
        _conexaoAplicacao = conexao.ConnectionString;
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        string conexaoAplicacao = _conexaoAplicacao
            ?? throw new InvalidOperationException("A conexão de testes ainda não foi criada.");
        string conexaoAdministrativa = _conexaoAdministrativa
            ?? throw new InvalidOperationException("A conexão administrativa de testes ainda não foi criada.");

        builder.UseEnvironment("Testing");
        builder.UseSetting("CustomDomains:Allowed:0", "go.example.test");
        builder.UseSetting("ConnectionStrings:linkpulse-runtime", conexaoAplicacao);
        builder.ConfigureServices(services =>
        {
            services.RemoveAll(typeof(StackExchange.Redis.IConnectionMultiplexer));
            services.RemoveAll<LinkPulseDbContext>();
            services.RemoveAll<DbContextOptions<LinkPulseDbContext>>();
            services.AddDbContext<LinkPulseDbContext>(options =>
                options.UseNpgsql(conexaoAdministrativa));
            services.RemoveAll<EmissorEmailAutenticacao>();
            services.AddSingleton<EmissorEmailAutenticacao>(EmissorEmail);
        });
    }

    async Task IAsyncLifetime.DisposeAsync()
    {
        await base.DisposeAsync();
        await _banco.DisposeAsync();
    }
}

public sealed class EmissorEmailAutenticacaoTeste : EmissorEmailAutenticacao
{
    private readonly ConcurrentDictionary<string, string> _tokens = new(StringComparer.OrdinalIgnoreCase);

    public EmissorEmailAutenticacaoTeste()
        : base(Options.Create(new ConfiguracaoEmail()))
    {
    }

    public override bool Configurado => true;

    public override Task EnviarRedefinicao(
        EmailRedefinicaoSenhaDTO dados,
        CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        _tokens[dados.Email] = dados.Token;
        return Task.CompletedTask;
    }

    public bool TryTakeToken(string email, out string token) =>
        _tokens.TryRemove(email, out token!);
}
