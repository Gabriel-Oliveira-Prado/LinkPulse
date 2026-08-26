using LinkPulse.Server.Data;
using LinkPulse.Server.Dtos;
using LinkPulse.Server.Models;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using System.Net;
using System.Net.Http.Json;
using Xunit;

namespace LinkPulse.Tests.Integration;

/// <summary>
/// Testes de integração da API LinkPulse usando WebApplicationFactory.
/// </summary>
[Trait("Category", "Integration")]
public class LinkApiIntegrationTests : IClassFixture<LinkPulseWebFactory>, IAsyncLifetime
{
    private readonly LinkPulseWebFactory _factory;
    private HttpClient _client = null!;

    public LinkApiIntegrationTests(LinkPulseWebFactory factory)
    {
        _factory = factory;
    }

    public async Task InitializeAsync()
    {
        _client = _factory.CreateClient();
        await CreateAnonymousSessionAsync(_client);
    }

    public Task DisposeAsync()
    {
        _client.Dispose();
        return Task.CompletedTask;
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

    [Fact(DisplayName = "API de gerenciamento sem sessão deve retornar 401")]
    public async Task ManagementApi_WithoutSession_Returns401()
    {
        using var anonymousClient = _factory.CreateClient();
        var response = await anonymousClient.GetAsync("/api/v1/links");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact(DisplayName = "Criação de sessão sem token CSRF deve retornar 400")]
    public async Task CreateSession_WithoutCsrf_Returns400()
    {
        using var client = _factory.CreateClient();
        var response = await client.PostAsync("/api/v1/auth/session", null);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact(DisplayName = "Sessão anônima deve criar cookie HttpOnly sem pedir conta")]
    public async Task CreateSession_CreatesProtectedAnonymousCookie()
    {
        using var client = _factory.CreateClient();
        await SetCsrfHeaderAsync(client);

        var response = await client.PostAsync("/api/v1/auth/session", null);

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.Contains(
            response.Headers.GetValues("Set-Cookie"),
            cookie => cookie.Contains("LinkPulse.AnonymousSession=", StringComparison.Ordinal) &&
                      cookie.Contains("httponly", StringComparison.OrdinalIgnoreCase) &&
                      cookie.Contains("samesite=strict", StringComparison.OrdinalIgnoreCase));

        await SetCsrfHeaderAsync(client);
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/api/v1/auth/session")).StatusCode);
    }

    [Fact(DisplayName = "Cada sessão anônima deve acessar somente os próprios links")]
    public async Task AnonymousSessions_IsolateLinkOwnership()
    {
        using var ownerClient = _factory.CreateClient();
        using var otherClient = _factory.CreateClient();
        await CreateAnonymousSessionAsync(ownerClient);
        await CreateAnonymousSessionAsync(otherClient);

        string slug = $"own-{Guid.NewGuid():N}"[..16];
        var createResponse = await ownerClient.PostAsJsonAsync(
            "/api/v1/links",
            new { OriginalUrl = "https://www.ownership-test.com", CustomSlug = slug });
        Assert.Equal(HttpStatusCode.Created, createResponse.StatusCode);

        var otherList = await (await otherClient.GetAsync("/api/v1/links"))
            .Content.ReadFromJsonAsync<PagedResult<LinkDto>>();
        Assert.DoesNotContain(otherList!.Items, link => link.Slug == slug);
        Assert.Equal(
            HttpStatusCode.NotFound,
            (await otherClient.GetAsync($"/api/v1/links/{slug}/stats")).StatusCode);

        using var publicClient = _factory.CreateClient(
            new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });
        Assert.Equal(HttpStatusCode.Redirect, (await publicClient.GetAsync($"/r/{slug}")).StatusCode);
    }

    [Fact(DisplayName = "Conta opcional deve preservar, recuperar e mesclar links do visitante")]
    public async Task OptionalAccount_PreservesAndRecoversGuestLinks()
    {
        string username = $"user_{Guid.NewGuid():N}"[..20];
        const string password = "test-password-123";
        string firstSlug = $"first-{Guid.NewGuid():N}"[..18];
        string secondSlug = $"next-{Guid.NewGuid():N}"[..18];

        Assert.Equal(HttpStatusCode.Created, (await _client.PostAsJsonAsync(
            "/api/v1/links",
            new { OriginalUrl = "https://www.before-account.com", CustomSlug = firstSlug })).StatusCode);

        var registerResponse = await _client.PostAsJsonAsync(
            "/api/v1/auth/register",
            new { Username = username, Password = password });
        Assert.Equal(HttpStatusCode.Created, registerResponse.StatusCode);
        await SetCsrfHeaderAsync(_client);

        var accountSession = await (await _client.GetAsync("/api/v1/auth/session"))
            .Content.ReadFromJsonAsync<SessionResponse>();
        Assert.False(accountSession!.IsGuest);
        Assert.Equal(username, accountSession.Username);

        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<LinkPulseDbContext>();
            var account = await db.Accounts.SingleAsync(item => item.NormalizedUsername == username.ToUpperInvariant());
            Assert.NotEqual(password, account.PasswordHash);
            Assert.True(account.PasswordHash.Length > password.Length);
        }

        Assert.Equal(HttpStatusCode.NoContent, (await _client.PostAsync("/api/v1/auth/logout", null)).StatusCode);
        await SetCsrfHeaderAsync(_client);

        var guestSession = await (await _client.GetAsync("/api/v1/auth/session"))
            .Content.ReadFromJsonAsync<SessionResponse>();
        Assert.True(guestSession!.IsGuest);

        var guestList = await (await _client.GetAsync("/api/v1/links"))
            .Content.ReadFromJsonAsync<PagedResult<LinkDto>>();
        Assert.DoesNotContain(guestList!.Items, link => link.Slug == firstSlug);

        Assert.Equal(HttpStatusCode.Created, (await _client.PostAsJsonAsync(
            "/api/v1/links",
            new { OriginalUrl = "https://www.after-logout.com", CustomSlug = secondSlug })).StatusCode);

        Assert.Equal(HttpStatusCode.NoContent, (await _client.PostAsJsonAsync(
            "/api/v1/auth/login",
            new { Username = username, Password = password })).StatusCode);
        await SetCsrfHeaderAsync(_client);

        var accountLinks = await (await _client.GetAsync("/api/v1/links?pageSize=50"))
            .Content.ReadFromJsonAsync<PagedResult<LinkDto>>();
        Assert.Contains(accountLinks!.Items, link => link.Slug == firstSlug);
        Assert.Contains(accountLinks.Items, link => link.Slug == secondSlug);
    }

    [Fact(DisplayName = "Login inválido deve manter a sessão no modo visitante")]
    public async Task OptionalAccount_InvalidLogin_KeepsGuestSession()
    {
        var response = await _client.PostAsJsonAsync(
            "/api/v1/auth/login",
            new { Username = "conta-inexistente", Password = "senha-incorreta" });

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        var session = await (await _client.GetAsync("/api/v1/auth/session"))
            .Content.ReadFromJsonAsync<SessionResponse>();
        Assert.True(session!.IsGuest);
    }

    [Fact(DisplayName = "Operação autenticada sem token CSRF deve retornar 400")]
    public async Task AuthenticatedMutation_WithoutCsrfToken_Returns400()
    {
        using var client = _factory.CreateClient();
        await CreateAnonymousSessionAsync(client);
        client.DefaultRequestHeaders.Remove("X-CSRF-TOKEN");

        var response = await client.PostAsJsonAsync(
            "/api/v1/links",
            new { OriginalUrl = "https://www.csrf-test.com" });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact(DisplayName = "Arquivos estáticos inexistentes devem retornar 404")]
    public async Task MissingStaticAsset_Returns404()
    {
        using var anonymousClient = _factory.CreateClient();

        var response = await anonymousClient.GetAsync("/assets/non-existing-test-file.js");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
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

        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<LinkPulseDbContext>();
            db.Clicks.Add(new Click
            {
                Id = Guid.NewGuid(),
                LinkId = created!.Id,
                Timestamp = DateTimeOffset.UtcNow,
                Referrer = "https://example.com",
                DeviceType = "Desktop"
            });
            await db.SaveChangesAsync();
        }

        var response = await _client.GetAsync($"/api/v1/links/{created!.Slug}/stats");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var stats = await response.Content.ReadFromJsonAsync<LinkStatsDto>();
        Assert.NotNull(stats);
        Assert.Equal(created.Slug, stats!.Slug);
        Assert.Equal(1, stats.TotalClicks);
        Assert.Equal(30, stats.ClicksByDay.Count);
        Assert.Equal(1, stats.TopReferrers.Single().Count);
        Assert.Equal("Desktop", stats.DeviceBreakdown.Single().DeviceType);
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

    [Fact(DisplayName = "DELETE /api/v1/links/clear-all deve limpar o banco relacional")]
    public async Task ClearAllLinks_WithConfirmation_RemovesAllLinks()
    {
        await _client.PostAsJsonAsync("/api/v1/links", new { OriginalUrl = "https://www.clear-all-test.com" });

        var deleteResponse = await _client.DeleteAsync("/api/v1/links/clear-all?confirm=true");
        Assert.Equal(HttpStatusCode.NoContent, deleteResponse.StatusCode);

        var list = await (await _client.GetAsync("/api/v1/links"))
            .Content.ReadFromJsonAsync<PagedResult<LinkDto>>();
        Assert.NotNull(list);
        Assert.Equal(0, list!.TotalCount);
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

    private static async Task CreateAnonymousSessionAsync(HttpClient client)
    {
        await SetCsrfHeaderAsync(client);
        var response = await client.PostAsync("/api/v1/auth/session", null);
        response.EnsureSuccessStatusCode();

        // O token CSRF deve ser renovado após a identidade da sessão mudar.
        await SetCsrfHeaderAsync(client);
    }

    private static async Task SetCsrfHeaderAsync(HttpClient client)
    {
        var response = await client.GetAsync("/api/v1/auth/csrf");
        response.EnsureSuccessStatusCode();
        var payload = await response.Content.ReadFromJsonAsync<CsrfTokenResponse>();

        client.DefaultRequestHeaders.Remove("X-CSRF-TOKEN");
        client.DefaultRequestHeaders.Add("X-CSRF-TOKEN", payload!.Token);
    }

    private sealed record CsrfTokenResponse(string Token);
    private sealed record SessionResponse(bool Authenticated, bool IsGuest, string? Username);
}
