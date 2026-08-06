using LinkPulse.Server.Data;
using LinkPulse.Server.Dtos;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Xunit;

namespace LinkPulse.Tests.Integration;

/// <summary>
/// Testes de integração da API LinkPulse usando WebApplicationFactory.
/// </summary>
[Trait("Category", "Integration")]
public class LinkApiIntegrationTests : IClassFixture<LinkPulseWebFactory>
{
    private readonly LinkPulseWebFactory _factory;
    private readonly HttpClient _client;
    private const string ValidApiKey = "test-api-key-integration";

    public LinkApiIntegrationTests(LinkPulseWebFactory factory)
    {
        _factory = factory;
        _client = factory.CreateClient();
        _client.DefaultRequestHeaders.Add("X-Api-Key", ValidApiKey);
    }

    [Fact(DisplayName = "POST /api/v1/links deve criar link e retornar 201")]
    public async Task CreateLink_ValidRequest_Returns201()
    {
        var payload = new { OriginalUrl = "https://www.example.com" };

        var response = await _client.PostAsJsonAsync("/api/v1/links", payload);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);

        var body = await response.Content.ReadFromJsonAsync<LinkDto>();
        Assert.NotNull(body);
        Assert.Equal("https://www.example.com", body!.OriginalUrl);
        Assert.NotEmpty(body.Slug);
        Assert.True(body.IsActive);
    }

    [Fact(DisplayName = "POST /api/v1/links com URL inválida deve retornar 400")]
    public async Task CreateLink_InvalidUrl_Returns400()
    {
        var payload = new { OriginalUrl = "not-a-url" };

        var response = await _client.PostAsJsonAsync("/api/v1/links", payload);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact(DisplayName = "POST /api/v1/links com slug customizado deve retornar slug exato")]
    public async Task CreateLink_CustomSlug_ReturnsExactSlug()
    {
        var payload = new { OriginalUrl = "https://www.github.com", CustomSlug = "meu-slug" };

        var response = await _client.PostAsJsonAsync("/api/v1/links", payload);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);

        var body = await response.Content.ReadFromJsonAsync<LinkDto>();
        Assert.Equal("meu-slug", body!.Slug);
    }

    [Fact(DisplayName = "POST /api/v1/links com slug duplicado deve retornar 409")]
    public async Task CreateLink_DuplicateSlug_Returns409()
    {
        var payload = new { OriginalUrl = "https://www.example.com", CustomSlug = "slug-duplicado" };

        await _client.PostAsJsonAsync("/api/v1/links", payload);

        var response = await _client.PostAsJsonAsync("/api/v1/links", payload);

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }

    [Fact(DisplayName = "POST /api/v1/links sem API Key deve retornar 401")]
    public async Task CreateLink_WithoutApiKey_Returns401()
    {
        using var anonClient = _factory.CreateClient();
        var payload = new { OriginalUrl = "https://www.example.com" };

        var response = await anonClient.PostAsJsonAsync("/api/v1/links", payload);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact(DisplayName = "GET /api/v1/links deve retornar lista paginada")]
    public async Task GetLinks_ReturnsPagedResult()
    {
        for (int i = 1; i <= 3; i++)
            await _client.PostAsJsonAsync("/api/v1/links", new { OriginalUrl = $"https://example{i}.com" });

        var response = await _client.GetAsync("/api/v1/links?page=1&pageSize=2");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var body = await response.Content.ReadFromJsonAsync<PagedResult<LinkDto>>();
        Assert.NotNull(body);
        Assert.Equal(2, body!.Items.Count);
        Assert.True(body.TotalCount >= 3);
    }

    [Fact(DisplayName = "GET /api/v1/links/{slug}/stats deve retornar analíticas")]
    public async Task GetStats_ExistingSlug_ReturnsStats()
    {
        var created = await (await _client.PostAsJsonAsync("/api/v1/links",
            new { OriginalUrl = "https://www.stats-test.com" }))
            .Content.ReadFromJsonAsync<LinkDto>();

        var response = await _client.GetAsync($"/api/v1/links/{created!.Slug}/stats");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var stats = await response.Content.ReadFromJsonAsync<LinkStatsDto>();
        Assert.NotNull(stats);
        Assert.Equal(created.Slug, stats!.Slug);
        Assert.Equal(0, stats.TotalClicks);
        Assert.Equal(30, stats.ClicksByDay.Count);
    }

    [Fact(DisplayName = "GET /api/v1/links/{slug}/stats com slug inexistente deve retornar 404")]
    public async Task GetStats_NonExistingSlug_Returns404()
    {
        var response = await _client.GetAsync("/api/v1/links/slug-nao-existe/stats");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact(DisplayName = "PATCH /api/v1/links/{slug}/toggle deve inverter IsActive")]
    public async Task ToggleLink_ChangesIsActive()
    {
        var created = await (await _client.PostAsJsonAsync("/api/v1/links",
            new { OriginalUrl = "https://www.toggle-test.com" }))
            .Content.ReadFromJsonAsync<LinkDto>();

        var toggleResponse = await _client.PatchAsync($"/api/v1/links/{created!.Slug}/toggle", null);
        Assert.Equal(HttpStatusCode.OK, toggleResponse.StatusCode);

        var toggled = await toggleResponse.Content.ReadFromJsonAsync<LinkDto>();
        Assert.False(toggled!.IsActive);

        var reactivateResponse = await _client.PatchAsync($"/api/v1/links/{created.Slug}/toggle", null);
        var reactivated = await reactivateResponse.Content.ReadFromJsonAsync<LinkDto>();
        Assert.True(reactivated!.IsActive);
    }

    [Fact(DisplayName = "PATCH expiration com data futura deve retornar 200")]
    public async Task UpdateExpiration_FutureDate_Returns200()
    {
        var created = await (await _client.PostAsJsonAsync("/api/v1/links",
            new { OriginalUrl = "https://www.expiration-test.com" }))
            .Content.ReadFromJsonAsync<LinkDto>();

        var futureDate = DateTimeOffset.UtcNow.AddDays(30);
        var response = await _client.PatchAsJsonAsync(
            $"/api/v1/links/{created!.Slug}/expiration",
            new { ExpiresAt = futureDate });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var updated = await response.Content.ReadFromJsonAsync<LinkDto>();
        Assert.NotNull(updated!.ExpiresAt);
        Assert.True(updated.ExpiresAt > DateTimeOffset.UtcNow);
    }

    [Fact(DisplayName = "PATCH expiration com data passada deve retornar 400")]
    public async Task UpdateExpiration_PastDate_Returns400()
    {
        var created = await (await _client.PostAsJsonAsync("/api/v1/links",
            new { OriginalUrl = "https://www.expiration-past.com" }))
            .Content.ReadFromJsonAsync<LinkDto>();

        var pastDate = DateTimeOffset.UtcNow.AddDays(-1);
        var response = await _client.PatchAsJsonAsync(
            $"/api/v1/links/{created!.Slug}/expiration",
            new { ExpiresAt = pastDate });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact(DisplayName = "DELETE /api/v1/links/{slug} deve retornar 204 e remover o link")]
    public async Task DeleteLink_ExistingSlug_Returns204()
    {
        var created = await (await _client.PostAsJsonAsync("/api/v1/links",
            new { OriginalUrl = "https://www.delete-test.com" }))
            .Content.ReadFromJsonAsync<LinkDto>();

        var deleteResponse = await _client.DeleteAsync($"/api/v1/links/{created!.Slug}");
        Assert.Equal(HttpStatusCode.NoContent, deleteResponse.StatusCode);

        var statsResponse = await _client.GetAsync($"/api/v1/links/{created.Slug}/stats");
        Assert.Equal(HttpStatusCode.NotFound, statsResponse.StatusCode);
    }

    [Fact(DisplayName = "GET /r/{slug} deve redirecionar para a URL original")]
    public async Task Redirect_ExistingSlug_Redirects()
    {
        var created = await (await _client.PostAsJsonAsync("/api/v1/links",
            new { OriginalUrl = "https://www.redirect-test.com" }))
            .Content.ReadFromJsonAsync<LinkDto>();

        using var noRedirectClient = _factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });

        var response = await noRedirectClient.GetAsync($"/r/{created!.Slug}");

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.Equal("https://www.redirect-test.com/", response.Headers.Location?.ToString());
    }

    [Fact(DisplayName = "GET /health deve retornar 200")]
    public async Task HealthCheck_ReturnsHealthy()
    {
        using var anonClient = _factory.CreateClient();
        var response = await anonClient.GetAsync("/health");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact(DisplayName = "GET /alive deve retornar 200")]
    public async Task AlivenessCheck_ReturnsAlive()
    {
        using var anonClient = _factory.CreateClient();
        var response = await anonClient.GetAsync("/alive");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }
}
