using Microsoft.AspNetCore.Mvc.Testing;
using System.Net;
using System.Net.Http.Json;
using System.Text;
using Xunit;

namespace LinkPulse.Tests.Integration;

[Trait("Category", "Fuzzing")]
public sealed class ApiFuzzingTests : IClassFixture<LinkPulseWebFactory>, IAsyncLifetime
{
    private readonly LinkPulseWebFactory _factory;
    private HttpClient _client = null!;

    public ApiFuzzingTests(LinkPulseWebFactory factory)
    {
        _factory = factory;
    }

    public async Task InitializeAsync()
    {
        _client = _factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false
        });
        await AtualizarCsrf();
        var response = await _client.PostAsync("/api/v1/auth/session", null);
        response.EnsureSuccessStatusCode();
        await AtualizarCsrf();
    }

    public Task DisposeAsync()
    {
        _client.Dispose();
        return Task.CompletedTask;
    }

    [Fact(DisplayName = "Fuzzing de escrita não deve causar erro 5xx nem vazar detalhes internos")]
    public async Task EscritasComJsonAleatorio_NaoCausam5xxNemVazamDetalhes()
    {
        string[] endpoints =
        [
            "/api/v1/links",
            "/api/v1/auth/register",
            "/api/v1/auth/login",
            "/api/v1/auth/forgot-password",
            "/api/v1/auth/reset-password",
            "/api/v1/auth/recover",
            "/api/v1/auth/change-password"
        ];
        var cargas = CriarCargasJson();

        foreach (string endpoint in endpoints)
        {
            foreach (string carga in cargas)
            {
                using var conteudo = new StringContent(carga, Encoding.UTF8, "application/json");
                using var response = await _client.PostAsync(endpoint, conteudo);
                await ValidarRespostaSegura(response, endpoint, carga.Length);
            }
        }
    }

    [Fact(DisplayName = "Fuzzing de URL, Unicode e tipos de conteúdo não deve causar erro 5xx")]
    public async Task EntradasEstruturadasHostis_NaoCausam5xx()
    {
        string[] urls =
        [
            "javascript:alert(1)",
            "file:///etc/passwd",
            "http://127.0.0.1/admin",
            "http://[::1]/",
            "http://169.254.169.254/latest/meta-data/",
            "https://example.com/<script>alert(1)</script>",
            "https://例え.テスト/ação?valor=ç",
            "https://example.com/%00",
            "https://user:password@example.com/private",
            new string('a', 4096)
        ];

        foreach (string url in urls)
        {
            using var response = await _client.PostAsJsonAsync("/api/v1/links", new
            {
                UrlOriginal = url,
                CodigoPersonalizado = "../segredo"
            });
            await ValidarRespostaSegura(response, "/api/v1/links", url.Length);
        }

        string[] tiposConteudo = ["text/plain", "application/xml", "application/octet-stream"];
        foreach (string tipoConteudo in tiposConteudo)
        {
            using var conteudo = new StringContent("<entrada>teste</entrada>", Encoding.UTF8, tipoConteudo);
            using var response = await _client.PostAsync("/api/v1/links", conteudo);
            await ValidarRespostaSegura(response, "/api/v1/links", conteudo.Headers.ContentLength ?? 0);
        }
    }

    [Fact(DisplayName = "Fuzzing de caminhos e consultas não deve contornar bloqueios nem causar erro 5xx")]
    public async Task CaminhosEConsultasHostis_NaoCausam5xx()
    {
        string[] caminhosSensiveis =
        [
            "/.git/config",
            "/%2e%2e/.env",
            "/%252e%252e%252fappsettings.json",
            "/secrets%2fprivate.key",
            "/.linkpulse%5cdata-protection-keys%5ckey.xml"
        ];

        foreach (string caminho in caminhosSensiveis)
        {
            using var response = await _client.GetAsync(caminho);
            Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
            Assert.Empty(await response.Content.ReadAsStringAsync());
        }

        string[] consultas =
        [
            "/api/v1/links?pagina=-2147483648&tamanhoPagina=2147483647",
            "/api/v1/links?pagina=abc&tamanhoPagina=%00",
            "/api/v1/links?busca=%25%27%20OR%201%3D1--",
            "/api/v1/links/inexistente/stats?dias=2147483647",
            "/api/v1/links/inexistente/stats?dias=-2147483648"
        ];

        foreach (string consulta in consultas)
        {
            using var response = await _client.GetAsync(consulta);
            await ValidarRespostaSegura(response, consulta, 0);
        }
    }

    private static List<string> CriarCargasJson()
    {
        var cargas = new List<string>
        {
            "",
            "{",
            "[",
            "null",
            "[]",
            "{}",
            "{\"valor\":NaN}",
            "{\"valor\":1e999999}",
            "{\"email\":{},\"senha\":[]}",
            "{\"urlOriginal\":\"\\uD800\"}",
            "{\"urlOriginal\":\"https://example.com\",\"urlOriginal\":null}",
            string.Concat(Enumerable.Repeat("{\"a\":", 80)) + "0" + new string('}', 80)
        };
        const string alfabeto = "{}[],:\\\"abcdefghijklmnopqrstuvwxyzABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789<>/%\\u0000 ";
        var aleatorio = new Random(0x4C50465A);
        for (int amostra = 0; amostra < 60; amostra++)
        {
            int tamanho = aleatorio.Next(0, 1024);
            cargas.Add(new string(
                Enumerable.Range(0, tamanho)
                    .Select(_ => alfabeto[aleatorio.Next(alfabeto.Length)])
                    .ToArray()));
        }

        return cargas;
    }

    private async Task AtualizarCsrf()
    {
        using var response = await _client.GetAsync("/api/v1/auth/csrf");
        response.EnsureSuccessStatusCode();
        var payload = await response.Content.ReadFromJsonAsync<CsrfTokenResponse>();
        _client.DefaultRequestHeaders.Remove("X-CSRF-TOKEN");
        _client.DefaultRequestHeaders.Add("X-CSRF-TOKEN", payload!.Token);
    }

    private static async Task ValidarRespostaSegura(
        HttpResponseMessage response,
        string alvo,
        long tamanhoCarga)
    {
        string corpo = await response.Content.ReadAsStringAsync();
        Assert.True(
            (int)response.StatusCode < 500,
            $"{alvo} retornou HTTP {(int)response.StatusCode} para uma carga de {tamanhoCarga} bytes.");
        Assert.DoesNotContain("System.", corpo, StringComparison.Ordinal);
        Assert.DoesNotContain("C:\\Users\\", corpo, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("stack trace", corpo, StringComparison.OrdinalIgnoreCase);
    }

    private sealed record CsrfTokenResponse(string Token);
}
