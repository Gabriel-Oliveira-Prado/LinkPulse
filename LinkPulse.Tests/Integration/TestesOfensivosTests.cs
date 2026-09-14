using System.Net;
using System.Net.Http.Json;
using System.Text;
using LinkPulse.Server.Data;
using LinkPulse.Server.Dtos;
using LinkPulse.Server.Configuration;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.Configuration;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Xunit;
using Xunit.Abstractions;

namespace LinkPulse.Tests.Integration;

// Todas as escritas usam exclusivamente o PostgreSQL descartável da fixture.
[Trait("Category", "Offensive")]
public sealed class TestesOfensivosTests(LinkPulseWebFactory factory, ITestOutputHelper output)
    : IClassFixture<LinkPulseWebFactory>
{
    [Theory]
    [InlineData("/api/v1/links")]
    [InlineData("/api/v1/links/export.csv")]
    [InlineData("/api/v1/links/alvo/stats")]
    [InlineData("/api/v1/auth/session")]
    public async Task SemCredenciais_NaoAcessaDados(string caminho)
    {
        using var client = NovoCliente();
        client.DefaultRequestHeaders.Add("X-User-Id", Guid.NewGuid().ToString());
        client.DefaultRequestHeaders.Add("X-Role", "admin");
        client.DefaultRequestHeaders.Add("Authorization", "Bearer eyJhbGciOiJub25lIn0.eyJyb2xlIjoiYWRtaW4ifQ.");
        using var response = await client.GetAsync(caminho);
        await EsperarStatus(response, HttpStatusCode.Unauthorized, "identidade forjada em headers");
    }

    [Fact]
    public async Task CookieAdulterado_NaoConcedeSessao()
    {
        using var owner = NovoCliente();
        await Csrf(owner);
        using var session = await owner.PostAsync("/api/v1/auth/session", null);
        session.EnsureSuccessStatusCode();
        string cookie = session.Headers.GetValues("Set-Cookie")
            .Single(value => value.StartsWith("LinkPulse.AnonymousSession=", StringComparison.Ordinal))
            .Split(';')[0];
        int indice = cookie.IndexOf('=') + 30;
        char[] adulterado = cookie.ToCharArray();
        adulterado[indice] = adulterado[indice] == 'A' ? 'B' : 'A';
        using var attacker = NovoCliente();
        attacker.DefaultRequestHeaders.Add("Cookie", new string(adulterado));
        using var response = await attacker.GetAsync("/api/v1/auth/session");
        await EsperarStatus(response, HttpStatusCode.Unauthorized, "cookie com assinatura alterada");
    }

    [Fact]
    public async Task CsrfAusenteFalsoOuDeOutraSessao_NaoAlteraLink()
    {
        using var victim = NovoCliente();
        using var attacker = NovoCliente();
        await Visitante(victim);
        await Visitante(attacker);
        var link = await CriarLink(victim);
        string tokenEstranho = attacker.DefaultRequestHeaders.GetValues("X-CSRF-TOKEN").Single();
        foreach (string? token in new string?[] { null, "token-forjado", tokenEstranho })
        {
            victim.DefaultRequestHeaders.Remove("X-CSRF-TOKEN");
            if (token is not null) victim.DefaultRequestHeaders.Add("X-CSRF-TOKEN", token);
            using var response = await victim.PatchAsync($"/api/v1/links/{link.Codigo}/toggle", null);
            await EsperarStatus(response, HttpStatusCode.BadRequest, "CSRF ausente, forjado ou de outra sessão");
        }
        var links = await victim.GetFromJsonAsync<ResultadoPaginadoDTO<LinkEncurtadoDTO>>("/api/v1/links");
        Assert.True(Assert.Single(links!.Itens).Ativo);
    }

    [Fact]
    public async Task IdorEMassAssignment_NaoAssumemLinksDaVitima()
    {
        using var victim = NovoCliente();
        using var attacker = NovoCliente();
        await Conta(victim);
        await Conta(attacker);
        var link = await CriarLink(victim);
        string proprietario;
        Guid? conta;
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<LinkPulseDbContext>();
            var salvo = await db.LinksEncurtados.SingleAsync(item => item.Id == link.Id);
            proprietario = salvo.IdProprietario;
            conta = salvo.IdUsuario;
        }
        attacker.DefaultRequestHeaders.Add("X-User-Id", conta.ToString());
        attacker.DefaultRequestHeaders.Add("X-Owner-Id", proprietario);
        string query = $"?idProprietario={Uri.EscapeDataString(proprietario)}&idUsuario={conta}";
        using var stats = await attacker.GetAsync($"/api/v1/links/{link.Codigo}/stats{query}");
        await EsperarStatus(stats, HttpStatusCode.NotFound, "IDOR em analytics com identidade da vítima");
        using var expiration = await attacker.PatchAsJsonAsync($"/api/v1/links/{link.Codigo}/expiration", new
        {
            ExpiraEm = DateTimeOffset.UtcNow.AddYears(1), IdProprietario = proprietario, IdUsuario = conta
        });
        await EsperarStatus(expiration, HttpStatusCode.NotFound, "IDOR em expiração");
        using var metadata = await attacker.PatchAsJsonAsync($"/api/v1/links/{link.Codigo}/metadata", new
        {
            Pasta = "invasor", IdProprietario = proprietario, IdUsuario = conta
        });
        await EsperarStatus(metadata, HttpStatusCode.NotFound, "IDOR em metadados");
        using var create = await attacker.PostAsJsonAsync("/api/v1/links", new
        {
            UrlOriginal = "https://example.com/attacker", Id = link.Id,
            IdProprietario = proprietario, IdUsuario = conta, Ativo = false, TotalCliques = 999999
        });
        await EsperarStatus(create, HttpStatusCode.Created, "campos extras não devem transferir propriedade");
        var created = (await create.Content.ReadFromJsonAsync<LinkEncurtadoDTO>())!;
        Assert.NotEqual(link.Id, created.Id);
        Assert.True(created.Ativo);
        Assert.Equal(0, created.TotalCliques);
        using var clear = await attacker.DeleteAsync("/api/v1/links/clear-all" + query + "&confirmar=true");
        await EsperarStatus(clear, HttpStatusCode.NoContent, "exclusão em massa limitada ao invasor de teste");
        var remaining = await victim.GetFromJsonAsync<ResultadoPaginadoDTO<LinkEncurtadoDTO>>("/api/v1/links");
        var preserved = Assert.Single(remaining!.Itens);
        Assert.Equal(link.Id, preserved.Id);
        Assert.Null(preserved.Pasta);
        Assert.Null(preserved.ExpiraEm);
    }

    [Theory]
    [InlineData("' OR '1'='1' --")]
    [InlineData("%' OR 1=1 --")]
    [InlineData("' UNION SELECT NULL --")]
    [InlineData("%")]
    public async Task SqlInjection_NaoAmpliaLeitura(string payload)
    {
        using var victim = NovoCliente();
        using var attacker = NovoCliente();
        await Visitante(victim);
        await Visitante(attacker);
        var secret = await CriarLink(victim);
        using var response = await attacker.GetAsync($"/api/v1/links?busca={Uri.EscapeDataString(payload)}");
        await EsperarStatus(response, HttpStatusCode.OK, "injeção SQL em busca");
        var result = (await response.Content.ReadFromJsonAsync<ResultadoPaginadoDTO<LinkEncurtadoDTO>>())!;
        Assert.Empty(result.Itens);
        Assert.DoesNotContain(secret.Codigo, await response.Content.ReadAsStringAsync());
    }

    [Theory]
    [InlineData("http://127.0.0.1/")]
    [InlineData("http://2130706433/")]
    [InlineData("http://0x7f000001/")]
    [InlineData("http://127.1/")]
    [InlineData("http://169.254.169.254/latest/meta-data/")]
    [InlineData("http://[::1]/")]
    [InlineData("http://[::ffff:127.0.0.1]/")]
    [InlineData("http://[::ffff:10.0.0.1]/")]
    [InlineData("http://[::ffff:192.168.1.1]/")]
    [InlineData("http://[::]/")]
    public async Task DestinosInternosDisfarcados_DevemSerRejeitados(string destino)
    {
        using var client = NovoCliente();
        await Visitante(client);
        // O teste somente tenta cadastrar o destino, nunca o acessa.
        using var response = await client.PostAsJsonAsync("/api/v1/links", new { UrlOriginal = destino });
        if (response.StatusCode == HttpStatusCode.Created)
        {
            var link = (await response.Content.ReadFromJsonAsync<LinkEncurtadoDTO>())!;
            using var redirect = await client.GetAsync($"/r/{link.Codigo}");
            output.WriteLine("Redirecionamento gerado (não seguido): HTTP {0}, Location={1}",
                (int)redirect.StatusCode, redirect.Headers.Location);
            Assert.Equal(HttpStatusCode.Redirect, redirect.StatusCode);
        }
        await EsperarStatus(response, HttpStatusCode.BadRequest, $"destino interno {destino}");
    }

    [Theory]
    [InlineData("/api/v1/links?criadoEm=9999-12-31")]
    [InlineData("/api/v1/links?criadoEm=0001-01-01")]
    [InlineData("/api/v1/links?pagina=2147483647&tamanhoPagina=50")]
    public async Task LimitesNumericos_NaoProvocam500(string caminho)
    {
        using var client = NovoCliente();
        await Visitante(client);
        using var response = await client.GetAsync(caminho);
        await SemDetalhesInternos(response);
        output.WriteLine("Limite numérico: {0} -> HTTP {1}", caminho, (int)response.StatusCode);
        Assert.True((int)response.StatusCode < 500, $"{caminho} causou HTTP {(int)response.StatusCode}.");
    }

    [Theory]
    [InlineData("%3Cimg%20src=x%20onerror=alert(1)%3E")]
    [InlineData("%3Cscript%3Ealert(1)%3C%2Fscript%3E")]
    public async Task XssRefletido_NaoProduzTagsExecutaveis(string payload)
    {
        using var client = NovoCliente();
        using var response = await client.GetAsync("/r/" + payload);
        await EsperarStatus(response, HttpStatusCode.NotFound, "XSS refletido na página de erro");
        string html = await response.Content.ReadAsStringAsync();
        Assert.DoesNotContain("<script>", html, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("<img ", html, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task CorpoAcimaDoLimite_EhRecusado()
    {
        using var client = NovoCliente();
        await Visitante(client);
        using var body = new StringContent("{\"pasta\":\"" + new string('x', 65536) + "\"}", Encoding.UTF8, "application/json");
        using var response = await client.PostAsync("/api/v1/links", body);
        await EsperarStatus(response, HttpStatusCode.RequestEntityTooLarge, "corpo maior que 64 KiB");
    }

    [Fact]
    public async Task Cors_NaoEntregaCredenciaisParaOutraOrigem()
    {
        using var client = NovoCliente();
        await Visitante(client);
        client.DefaultRequestHeaders.Add("Origin", "https://evil.example");
        using var response = await client.GetAsync("/api/v1/auth/session");
        await EsperarStatus(response, HttpStatusCode.OK, "CORS controla leitura no navegador");
        Assert.False(response.Headers.Contains("Access-Control-Allow-Origin"));
        Assert.False(response.Headers.Contains("Access-Control-Allow-Credentials"));
    }

    [Fact]
    public async Task RateLimit_NaoAceitaTrocaDeIpPorHeaderNaoConfiavel()
    {
        var builder = WebApplication.CreateBuilder(new WebApplicationOptions
        {
            EnvironmentName = "Testing"
        });
        builder.WebHost.UseTestServer();
        builder.Configuration.AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["AllowedHosts"] = "localhost",
            ["AllowedFrontendOrigins"] = "https://app.example.test"
        });
        builder.AdicionarHttp();
        builder.AdicionarLimitesRequisicao();
        await using var app = builder.Build();
        app.Use(async (context, nextRequest) =>
        {
            context.Connection.RemoteIpAddress = IPAddress.Parse("203.0.113.10");
            await nextRequest();
        });
        app.UsarHttp();
        app.UseRouting();
        app.UseRateLimiter();
        app.MapPost("/probe", () => Results.NoContent()).RequireRateLimiting("SessionPolicy");
        await app.StartAsync();
        using var client = app.GetTestClient();
        // Exercita a política real (10/min fora de Development) num endpoint
        // descartável. As rotas e a validação CSRF são cobertas separadamente.
        for (int indice = 0; indice < 12; indice++)
        {
            using var request = new HttpRequestMessage(HttpMethod.Post, "/probe");
            request.Headers.Add("X-Forwarded-For", $"198.51.100.{indice + 1}");
            using var response = await client.SendAsync(request);
            await EsperarStatus(response,
                indice < 10 ? HttpStatusCode.NoContent : HttpStatusCode.TooManyRequests,
                "tentativa limitada com X-Forwarded-For variável");
        }
    }

    private HttpClient NovoCliente() => factory.CreateClient(new WebApplicationFactoryClientOptions
    {
        AllowAutoRedirect = false
    });

    private static async Task Csrf(HttpClient client)
    {
        var csrf = await client.GetFromJsonAsync<CsrfResponse>("/api/v1/auth/csrf");
        client.DefaultRequestHeaders.Remove("X-CSRF-TOKEN");
        client.DefaultRequestHeaders.Add("X-CSRF-TOKEN", csrf!.Token);
    }

    private static async Task Visitante(HttpClient client)
    {
        await Csrf(client);
        using var session = await client.PostAsync("/api/v1/auth/session", null);
        session.EnsureSuccessStatusCode();
        await Csrf(client);
    }

    private static async Task Conta(HttpClient client)
    {
        await Visitante(client);
        using var response = await client.PostAsJsonAsync("/api/v1/auth/register", new
        {
            Email = $"pentest-{Guid.NewGuid():N}@example.test", Senha = "Pentest-Isolado-2026!"
        });
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        await Csrf(client);
    }

    private static async Task<LinkEncurtadoDTO> CriarLink(HttpClient client)
    {
        using var response = await client.PostAsJsonAsync("/api/v1/links", new
        {
            UrlOriginal = "https://example.com/protected",
            CodigoPersonalizado = $"pent-{Guid.NewGuid():N}"[..19]
        });
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<LinkEncurtadoDTO>())!;
    }

    private async Task EsperarStatus(HttpResponseMessage response, HttpStatusCode expected, string tentativa)
    {
        output.WriteLine("{0} -> HTTP {1}", tentativa, (int)response.StatusCode);
        await SemDetalhesInternos(response);
        Assert.Equal(expected, response.StatusCode);
    }

    private static async Task SemDetalhesInternos(HttpResponseMessage response)
    {
        string body = await response.Content.ReadAsStringAsync();
        Assert.DoesNotContain("System.", body, StringComparison.Ordinal);
        Assert.DoesNotContain("C:\\Users\\", body, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("stack trace", body, StringComparison.OrdinalIgnoreCase);
    }

    private sealed record CsrfResponse(string Token);
}
