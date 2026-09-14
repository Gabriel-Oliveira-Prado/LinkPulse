using System.Net;
using LinkPulse.Server.Configuration;
using LinkPulse.Server.Endpoints;
using LinkPulse.Server.OpenApi;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Hosting.Server;
using Microsoft.AspNetCore.Hosting.Server.Features;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace LinkPulse.Tests;

public sealed class SegurancaHttpTests
{
    [Theory]
    [InlineData("Development", "http://localhost:5180", "http://localhost:5180/")]
    [InlineData("Production", null, "/")]
    [InlineData("Production", "https://app.example.test", "https://app.example.test/")]
    public async Task Pagina404_UsaLogoCompartilhadaEApontaParaHome(
        string ambiente, string? frontendUrl, string destino)
    {
        await using var app = CriarAplicacao(ambiente, frontendUrl: frontendUrl);
        await app.StartAsync();
        using var client = app.GetTestClient();
        using var response = await client.GetAsync("/pagina/inexistente");
        string html = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Equal("text/html", response.Content.Headers.ContentType?.MediaType);
        Assert.Contains("Página não encontrada", html);
        Assert.Contains($"href=\"{destino}\"", html);
        using var recurso = typeof(PaginasErro).Assembly.GetManifestResourceStream("LinkPulse.Logo.svg")!;
        using var leitor = new StreamReader(recurso);
        Assert.Contains(await leitor.ReadToEndAsync(), html);
        Assert.DoesNotContain("M0 10 H12", html);
        Assert.DoesNotContain("<script", html);

        if (destino == "/")
        {
            using var home = await client.GetAsync(destino);
            Assert.Equal(HttpStatusCode.OK, home.StatusCode);
        }
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("javascript:alert(1)")]
    [InlineData("//example.test")]
    public void Pagina404_UrlInicialInvalidaUsaRaiz(string? frontendUrl)
    {
        var configuracao = new ConfigurationBuilder().AddInMemoryCollection(
            new Dictionary<string, string?> { ["Frontend:Url"] = frontendUrl }).Build();
        Assert.Equal("/", PaginasErro.ObterUrlInicial(configuracao));
    }

    [Theory]
    [InlineData("pagina")]
    [InlineData("link")]
    [InlineData("expirado")]
    public void PaginasErro_CodificamConteudoECompartilhamBotao(string tipo)
    {
        const string entrada = "<script>alert(1)</script>";
        const string destino = "https://app.example.test/?a=1&b=2";
        string html = tipo switch
        {
            "link" => PaginasErro.LinkNaoEncontrado(entrada, destino),
            "expirado" => PaginasErro.LinkExpiradoOuInativo(entrada, destino),
            _ => PaginasErro.PaginaNaoEncontrada(entrada, destino)
        };
        Assert.Contains(WebUtility.HtmlEncode(entrada), html);
        Assert.DoesNotContain(entrada, html);
        Assert.Contains("href=\"https://app.example.test/?a=1&amp;b=2\"", html);
        Assert.Equal(1, html.Split("Ir para o LinkPulse").Length - 1);
    }

    [Theory]
    [InlineData("Production", "/", HttpStatusCode.OK)]
    [InlineData("Staging", "/api/inexistente", HttpStatusCode.NotFound)]
    [InlineData("Development", "/", HttpStatusCode.OK)]
    public async Task Respostas_ProtegemScriptsFramesEPermissoes(
        string ambiente, string caminho, HttpStatusCode status)
    {
        await using var app = CriarAplicacao(ambiente);
        await app.StartAsync();
        using var client = app.GetTestClient();
        using var response = await client.GetAsync(caminho);

        Assert.Equal(status, response.StatusCode);
        string csp = Assert.Single(response.Headers.GetValues("Content-Security-Policy"));
        Assert.Contains("script-src 'self';", csp);
        Assert.Contains("script-src-attr 'none'", csp);
        Assert.Contains("connect-src 'self';", csp);
        Assert.Contains("frame-ancestors 'none'", csp);
        Assert.Contains("base-uri 'none'", csp);
        Assert.Contains("object-src 'none'", csp);
        Assert.DoesNotContain("unsafe-eval", csp);
        Assert.Contains("style-src 'self' 'unsafe-inline'", csp);
        Assert.Contains("geolocation=()", Assert.Single(response.Headers.GetValues("Permissions-Policy")));
        Assert.Equal("nosniff", Assert.Single(response.Headers.GetValues("X-Content-Type-Options")));
        Assert.Equal("DENY", Assert.Single(response.Headers.GetValues("X-Frame-Options")));
    }

    [Theory]
    [InlineData("Development", "/swagger/index.html", HttpStatusCode.OK)]
    [InlineData("Development", "/swagger/v1/swagger.json", HttpStatusCode.OK)]
    [InlineData("Staging", "/swagger/index.html", HttpStatusCode.NotFound)]
    [InlineData("Staging", "/swagger/v1/swagger.json", HttpStatusCode.NotFound)]
    [InlineData("Production", "/swagger/index.html", HttpStatusCode.NotFound)]
    [InlineData("Production", "/swagger/v1/swagger.json", HttpStatusCode.NotFound)]
    public async Task Swagger_DisponivelSomenteEmDesenvolvimento(
        string ambiente, string caminho, HttpStatusCode status)
    {
        await using var app = CriarAplicacao(ambiente);
        await app.StartAsync();
        using var client = app.GetTestClient();
        using var response = await client.GetAsync(caminho);
        Assert.Equal(status, response.StatusCode);
        string csp = Assert.Single(response.Headers.GetValues("Content-Security-Policy"));
        Assert.Equal(ambiente == "Development", csp.Contains("script-src 'self' 'unsafe-inline'"));
    }

    [Theory]
    [InlineData("localhost", HttpStatusCode.OK)]
    [InlineData("go.example.test", HttpStatusCode.OK)]
    [InlineData("GO.EXAMPLE.TEST:8080", HttpStatusCode.OK)]
    [InlineData("evil.example", HttpStatusCode.BadRequest)]
    [InlineData("go.example.test.evil.example", HttpStatusCode.BadRequest)]
    public async Task Host_ExigeNomeExplicitamentePermitido(string host, HttpStatusCode status)
    {
        await using var app = CriarAplicacao("Production");
        await app.StartAsync();
        using var client = app.GetTestClient();
        using var request = new HttpRequestMessage(HttpMethod.Get, "/");
        request.Headers.Host = host;
        request.Headers.Add("X-Forwarded-Host", "go.example.test");
        using var response = await client.SendAsync(request);
        Assert.Equal(status, response.StatusCode);
        if (status == HttpStatusCode.BadRequest)
            Assert.Empty(await response.Content.ReadAsStringAsync());
    }

    [Theory]
    [InlineData("")]
    [InlineData("*")]
    [InlineData("localhost;*.example.test")]
    [InlineData("https://example.test")]
    [InlineData("example.test:8080")]
    public void Host_RecusaConfiguracaoQueDesativaFiltro(string hosts)
    {
        Assert.Throws<InvalidOperationException>(() => CriarAplicacao("Production", hosts));
    }

    [Theory]
    [InlineData("/.env")]
    [InlineData("/.git/config")]
    [InlineData("/appsettings.json")]
    [InlineData("/package.json")]
    [InlineData("/vite.config.js")]
    [InlineData("/src/App.jsx")]
    [InlineData("/@vite/client")]
    [InlineData("/@fs/C:/project/Program.cs")]
    [InlineData("/assets/index.js.map")]
    public async Task Publicacao_NaoEntregaFontesOuSegredos(string caminho)
    {
        await using var app = CriarAplicacao("Production");
        await app.StartAsync();
        using var client = app.GetTestClient();
        using var response = await client.GetAsync(caminho);
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Empty(await response.Content.ReadAsStringAsync());
        Assert.True(response.Headers.CacheControl?.NoStore);
    }

    [Fact]
    public async Task Kestrel_NaoRevelaServidor()
    {
        await using var app = CriarAplicacao("Production", kestrel: true);
        await app.StartAsync();
        var addresses = app.Services.GetRequiredService<IServer>()
            .Features.Get<IServerAddressesFeature>()!;
        using var client = new HttpClient { BaseAddress = new Uri(Assert.Single(addresses.Addresses)) };
        using var response = await client.GetAsync("/");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.False(response.Headers.Contains("Server"));
    }

    private static WebApplication CriarAplicacao(
        string ambiente, string hosts = "localhost;127.0.0.1;go.example.test", bool kestrel = false,
        string? frontendUrl = null)
    {
        var builder = WebApplication.CreateBuilder(new WebApplicationOptions
        {
            EnvironmentName = ambiente,
            ApplicationName = typeof(ConfiguracaoHttp).Assembly.FullName
        });
        builder.Configuration.AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["AllowedHosts"] = hosts,
            ["AllowedFrontendOrigins"] = "https://app.example.test",
            ["Frontend:Url"] = frontendUrl,
            ["Logging:LogLevel:Default"] = "None"
        });
        if (kestrel)
            builder.WebHost.UseKestrel().UseUrls("http://127.0.0.1:0");
        else
            builder.WebHost.UseTestServer();
        builder.AdicionarHttp();
        var app = builder.Build();
        app.UsarHttp();
        app.UsarCabecalhosSeguranca();
        app.UsarDocumentacaoOpenApi();
        app.UsarPaginasErro();
        app.MapGet("/", () => Results.Content("<html><body>LinkPulse</body></html>", "text/html"));
        return app;
    }
}
