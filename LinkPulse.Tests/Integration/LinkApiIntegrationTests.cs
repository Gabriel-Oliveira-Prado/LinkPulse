using LinkPulse.Server.Data;
using LinkPulse.Server.Dtos;
using LinkPulse.Server.Models;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using System.Net;
using System.Net.Http.Json;
using System.Text;
using Xunit;

namespace LinkPulse.Tests.Integration;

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

        var body = await response.Content.ReadFromJsonAsync<LinkEncurtadoDto>();
        Assert.NotNull(body);
        Assert.Equal("https://www.example.com", body!.UrlOriginal);
        Assert.NotEmpty(body.Codigo);
        Assert.True(body.Ativo);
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

        var body = await response.Content.ReadFromJsonAsync<LinkEncurtadoDto>();
        Assert.Equal("meu-slug", body!.Codigo);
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
            .Content.ReadFromJsonAsync<ResultadoPaginado<LinkEncurtadoDto>>();
        Assert.DoesNotContain(otherList!.Itens, link => link.Codigo == slug);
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
        string email = $"user_{Guid.NewGuid():N}@example.com";
        const string password = "test-password-123";
        string firstSlug = $"first-{Guid.NewGuid():N}"[..18];
        string secondSlug = $"next-{Guid.NewGuid():N}"[..18];

        Assert.Equal(HttpStatusCode.Created, (await _client.PostAsJsonAsync(
            "/api/v1/links",
            new { OriginalUrl = "https://www.before-account.com", CustomSlug = firstSlug })).StatusCode);

        var registerResponse = await _client.PostAsJsonAsync(
            "/api/v1/auth/register",
            new { Email = email, Password = password });
        Assert.Equal(HttpStatusCode.Created, registerResponse.StatusCode);
        await SetCsrfHeaderAsync(_client);

        var accountSession = await (await _client.GetAsync("/api/v1/auth/session"))
            .Content.ReadFromJsonAsync<SessionResponse>();
        Assert.False(accountSession!.IsGuest);
        Assert.Equal(email, accountSession.Email);

        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<LinkPulseDbContext>();
            var account = await db.Usuarios.SingleAsync(item => item.EmailNormalizado == email.ToUpperInvariant());
            var firstLink = await db.LinksEncurtados.SingleAsync(item => item.Codigo == firstSlug);
            Assert.NotEqual(password, account.HashSenha);
            Assert.True(account.HashSenha.Length > password.Length);
            Assert.Equal(account.Id, firstLink.IdUsuario);
        }

        Assert.Equal(HttpStatusCode.NoContent, (await _client.PostAsync("/api/v1/auth/logout", null)).StatusCode);
        await SetCsrfHeaderAsync(_client);

        var guestSession = await (await _client.GetAsync("/api/v1/auth/session"))
            .Content.ReadFromJsonAsync<SessionResponse>();
        Assert.True(guestSession!.IsGuest);

        var guestList = await (await _client.GetAsync("/api/v1/links"))
            .Content.ReadFromJsonAsync<ResultadoPaginado<LinkEncurtadoDto>>();
        Assert.DoesNotContain(guestList!.Itens, link => link.Codigo == firstSlug);

        Assert.Equal(HttpStatusCode.Created, (await _client.PostAsJsonAsync(
            "/api/v1/links",
            new { OriginalUrl = "https://www.after-logout.com", CustomSlug = secondSlug })).StatusCode);

        Assert.Equal(HttpStatusCode.NoContent, (await _client.PostAsJsonAsync(
            "/api/v1/auth/login",
            new { Email = email.ToUpperInvariant(), Password = password })).StatusCode);
        await SetCsrfHeaderAsync(_client);

        var accountLinks = await (await _client.GetAsync("/api/v1/links?pageSize=50"))
            .Content.ReadFromJsonAsync<ResultadoPaginado<LinkEncurtadoDto>>();
        Assert.Contains(accountLinks!.Itens, link => link.Codigo == firstSlug);
        Assert.Contains(accountLinks.Itens, link => link.Codigo == secondSlug);

        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<LinkPulseDbContext>();
            var account = await db.Usuarios.SingleAsync(item => item.EmailNormalizado == email.ToUpperInvariant());
            var linkedAccountIds = await db.LinksEncurtados
                .Where(item => item.Codigo == firstSlug || item.Codigo == secondSlug)
                .Select(item => item.IdUsuario)
                .ToListAsync();
            Assert.Equal(2, linkedAccountIds.Count);
            Assert.All(linkedAccountIds, accountId => Assert.Equal(account.Id, accountId));
        }
    }

    [Fact(DisplayName = "Login inválido deve manter a sessão no modo visitante")]
    public async Task OptionalAccount_InvalidLogin_KeepsGuestSession()
    {
        var response = await _client.PostAsJsonAsync(
            "/api/v1/auth/login",
            new { Email = "conta-inexistente@example.com", Password = "senha-incorreta" });

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        var session = await (await _client.GetAsync("/api/v1/auth/session"))
            .Content.ReadFromJsonAsync<SessionResponse>();
        Assert.True(session!.IsGuest);
    }

    [Fact(DisplayName = "Contas diferentes não devem visualizar nem alterar links umas das outras")]
    public async Task Accounts_IsolateLinkOwnership()
    {
        using var ownerClient = _factory.CreateClient();
        using var otherClient = _factory.CreateClient();
        await CreateAnonymousSessionAsync(ownerClient);
        await CreateAnonymousSessionAsync(otherClient);

        string ownerEmail = $"owner_{Guid.NewGuid():N}@example.com";
        string otherEmail = $"other_{Guid.NewGuid():N}@example.com";
        const string password = "isolated-password-123";
        await ownerClient.PostAsJsonAsync("/api/v1/auth/register", new { Email = ownerEmail, Password = password });
        await otherClient.PostAsJsonAsync("/api/v1/auth/register", new { Email = otherEmail, Password = password });
        await SetCsrfHeaderAsync(ownerClient);
        await SetCsrfHeaderAsync(otherClient);

        string slug = $"private-{Guid.NewGuid():N}"[..19];
        Assert.Equal(HttpStatusCode.Created, (await ownerClient.PostAsJsonAsync(
            "/api/v1/links",
            new { OriginalUrl = "https://www.private-account-link.com", CustomSlug = slug })).StatusCode);

        Assert.Equal(HttpStatusCode.NotFound, (await otherClient.GetAsync($"/api/v1/links/{slug}/stats")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await otherClient.PatchAsync($"/api/v1/links/{slug}/toggle", null)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await otherClient.DeleteAsync($"/api/v1/links/{slug}")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await ownerClient.GetAsync($"/api/v1/links/{slug}/stats")).StatusCode);
    }

    [Fact(DisplayName = "Endpoints de conta devem rejeitar escrita sem CSRF")]
    public async Task AccountMutation_WithoutCsrf_Returns400()
    {
        using var client = _factory.CreateClient();
        await CreateAnonymousSessionAsync(client);
        client.DefaultRequestHeaders.Remove("X-CSRF-TOKEN");

        var response = await client.PostAsJsonAsync(
            "/api/v1/auth/register",
            new { Email = $"csrf_{Guid.NewGuid():N}@example.com", Password = "csrf-password-123" });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact(DisplayName = "Cadastro simultâneo deve permitir somente uma conta com o mesmo e-mail")]
    public async Task Register_ConcurrentDuplicateEmail_AllowsOnlyOne()
    {
        using var firstClient = _factory.CreateClient();
        using var secondClient = _factory.CreateClient();
        await CreateAnonymousSessionAsync(firstClient);
        await CreateAnonymousSessionAsync(secondClient);
        string email = $"race_{Guid.NewGuid():N}@example.com";

        var responses = await Task.WhenAll(
            firstClient.PostAsJsonAsync("/api/v1/auth/register", new { Email = email, Password = "concurrency-password-123" }),
            secondClient.PostAsJsonAsync("/api/v1/auth/register", new { Email = email, Password = "concurrency-password-123" }));

        Assert.Single(responses, response => response.StatusCode == HttpStatusCode.Created);
        Assert.Single(responses, response => response.StatusCode == HttpStatusCode.Conflict);
    }

    [Fact(DisplayName = "Cadastro deve rejeitar e-mail inválido")]
    public async Task Register_InvalidEmail_Returns400()
    {
        using var client = _factory.CreateClient();
        await CreateAnonymousSessionAsync(client);

        var response = await client.PostAsJsonAsync(
            "/api/v1/auth/register",
            new { Email = "email-invalido", Password = "valid-password-123" });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact(DisplayName = "Cinco senhas incorretas devem bloquear temporariamente a conta")]
    public async Task Login_RepeatedFailures_LocksAccount()
    {
        using var client = _factory.CreateClient();
        await CreateAnonymousSessionAsync(client);
        string email = $"locked_{Guid.NewGuid():N}@example.com";
        const string password = "correct-password-123";
        await client.PostAsJsonAsync("/api/v1/auth/register", new { Email = email, Password = password });
        await SetCsrfHeaderAsync(client);
        await client.PostAsync("/api/v1/auth/logout", null);
        await SetCsrfHeaderAsync(client);

        HttpResponseMessage? lastFailure = null;
        for (int attempt = 0; attempt < 5; attempt++)
        {
            lastFailure = await client.PostAsJsonAsync(
                "/api/v1/auth/login",
                new { Email = email, Password = "incorrect-password" });
        }

        Assert.Equal(HttpStatusCode.TooManyRequests, lastFailure!.StatusCode);
        Assert.Equal(HttpStatusCode.TooManyRequests, (await client.PostAsJsonAsync(
            "/api/v1/auth/login",
            new { Email = email, Password = password })).StatusCode);
    }

    [Fact(DisplayName = "Código de recuperação deve redefinir senha e ser rotacionado")]
    public async Task RecoveryCode_ResetsPasswordAndRotates()
    {
        using var client = _factory.CreateClient();
        await CreateAnonymousSessionAsync(client);
        string email = $"recover_{Guid.NewGuid():N}@example.com";
        const string originalPassword = "original-password-123";
        const string replacementPassword = "replacement-password-123";

        var registration = await (await client.PostAsJsonAsync(
            "/api/v1/auth/register",
            new { Email = email, Password = originalPassword }))
            .Content.ReadFromJsonAsync<RegistrationResponse>();
        Assert.False(string.IsNullOrWhiteSpace(registration!.RecoveryCode));

        await SetCsrfHeaderAsync(client);
        await client.PostAsync("/api/v1/auth/logout", null);
        await SetCsrfHeaderAsync(client);

        var recoveryResponse = await client.PostAsJsonAsync(
            "/api/v1/auth/recover",
            new { Email = email, RecoveryCode = registration.RecoveryCode, NewPassword = replacementPassword });
        Assert.Equal(HttpStatusCode.OK, recoveryResponse.StatusCode);
        var recovered = await recoveryResponse.Content.ReadFromJsonAsync<RegistrationResponse>();
        Assert.NotEqual(registration.RecoveryCode, recovered!.RecoveryCode);

        await SetCsrfHeaderAsync(client);
        await client.PostAsync("/api/v1/auth/logout", null);
        await SetCsrfHeaderAsync(client);
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.PostAsJsonAsync(
            "/api/v1/auth/recover",
            new { Email = email, RecoveryCode = registration.RecoveryCode, NewPassword = "another-password-123" })).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await client.PostAsJsonAsync(
            "/api/v1/auth/login",
            new { Email = email, Password = replacementPassword })).StatusCode);
    }

    [Fact(DisplayName = "Link por e-mail deve redefinir a senha uma única vez")]
    public async Task PasswordResetEmail_ResetsPasswordOnlyOnce()
    {
        using var client = _factory.CreateClient();
        await CreateAnonymousSessionAsync(client);
        string email = $"mail-reset-{Guid.NewGuid():N}@example.com";
        const string originalPassword = "email-original-password-123";
        const string replacementPassword = "email-replacement-password-123";

        Assert.Equal(HttpStatusCode.Created, (await client.PostAsJsonAsync(
            "/api/v1/auth/register",
            new { Email = email, Password = originalPassword })).StatusCode);
        await SetCsrfHeaderAsync(client);
        await client.PostAsync("/api/v1/auth/logout", null);
        await SetCsrfHeaderAsync(client);

        Assert.Equal(HttpStatusCode.Accepted, (await client.PostAsJsonAsync(
            "/api/v1/auth/forgot-password",
            new { Email = email })).StatusCode);
        Assert.True(_factory.EmailSender.TryTakeToken(email, out string token));

        var resetResponse = await client.PostAsJsonAsync(
            "/api/v1/auth/reset-password",
            new { Token = token, NewPassword = replacementPassword });
        Assert.Equal(HttpStatusCode.OK, resetResponse.StatusCode);
        var resetResult = await resetResponse.Content.ReadFromJsonAsync<RegistrationResponse>();
        Assert.False(string.IsNullOrWhiteSpace(resetResult!.RecoveryCode));

        await SetCsrfHeaderAsync(client);
        await client.PostAsync("/api/v1/auth/logout", null);
        await SetCsrfHeaderAsync(client);
        Assert.Equal(HttpStatusCode.BadRequest, (await client.PostAsJsonAsync(
            "/api/v1/auth/reset-password",
            new { Token = token, NewPassword = "another-email-password-123" })).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await client.PostAsJsonAsync(
            "/api/v1/auth/login",
            new { Email = email, Password = replacementPassword })).StatusCode);
    }

    [Fact(DisplayName = "Esqueci a senha não deve revelar se o e-mail existe")]
    public async Task ForgotPassword_UnknownEmail_ReturnsAccepted()
    {
        var response = await _client.PostAsJsonAsync(
            "/api/v1/auth/forgot-password",
            new { Email = $"unknown-{Guid.NewGuid():N}@example.com" });

        Assert.Equal(HttpStatusCode.Accepted, response.StatusCode);
    }

    [Fact(DisplayName = "Troca de senha deve revogar cookies antigos da conta")]
    public async Task ChangePassword_RevokesOtherSessions()
    {
        using var firstClient = _factory.CreateClient();
        using var secondClient = _factory.CreateClient();
        await CreateAnonymousSessionAsync(firstClient);
        await CreateAnonymousSessionAsync(secondClient);
        string email = $"stamp_{Guid.NewGuid():N}@example.com";
        const string originalPassword = "stamp-password-123";

        await firstClient.PostAsJsonAsync("/api/v1/auth/register", new { Email = email, Password = originalPassword });
        await SetCsrfHeaderAsync(firstClient);
        await secondClient.PostAsJsonAsync("/api/v1/auth/login", new { Email = email, Password = originalPassword });
        await SetCsrfHeaderAsync(secondClient);

        Assert.Equal(HttpStatusCode.NoContent, (await firstClient.PostAsJsonAsync(
            "/api/v1/auth/change-password",
            new { CurrentPassword = originalPassword, NewPassword = "new-stamp-password-123" })).StatusCode);
        await SetCsrfHeaderAsync(firstClient);

        Assert.Equal(HttpStatusCode.Unauthorized, (await secondClient.GetAsync("/api/v1/auth/session")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await firstClient.GetAsync("/api/v1/auth/session")).StatusCode);
    }

    [Fact(DisplayName = "Exclusão de conta deve apagar seus links e analytics")]
    public async Task DeleteAccount_RemovesOwnedData()
    {
        using var client = _factory.CreateClient();
        await CreateAnonymousSessionAsync(client);
        string email = $"delete_{Guid.NewGuid():N}@example.com";
        const string password = "delete-password-123";
        string slug = $"gone-{Guid.NewGuid():N}"[..17];

        await client.PostAsJsonAsync("/api/v1/auth/register", new { Email = email, Password = password });
        await SetCsrfHeaderAsync(client);
        await client.PostAsJsonAsync(
            "/api/v1/links",
            new { OriginalUrl = "https://www.deleted-account.com", CustomSlug = slug });

        using var request = new HttpRequestMessage(HttpMethod.Delete, "/api/v1/auth/account")
        {
            Content = JsonContent.Create(new { Password = password, Confirm = true })
        };
        var deleteResponse = await client.SendAsync(request);
        Assert.Equal(HttpStatusCode.NoContent, deleteResponse.StatusCode);

        using var publicClient = _factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });
        Assert.Equal(HttpStatusCode.NotFound, (await publicClient.GetAsync($"/r/{slug}")).StatusCode);
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<LinkPulseDbContext>();
        Assert.False(await db.Usuarios.AnyAsync(account => account.EmailNormalizado == email.ToUpperInvariant()));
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
    public async Task GetLinks_ReturnsResultadoPaginado()
    {
        for (int i = 1; i <= 3; i++)
            await _client.PostAsJsonAsync("/api/v1/links", new { OriginalUrl = $"https://example{i}.com" });

        var response = await _client.GetAsync("/api/v1/links?page=1&pageSize=2");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var body = await response.Content.ReadFromJsonAsync<ResultadoPaginado<LinkEncurtadoDto>>();
        Assert.NotNull(body);
        Assert.Equal(2, body!.Itens.Count);
        Assert.True(body.TotalItens >= 3);
    }

    [Fact(DisplayName = "GET /api/v1/links/{slug}/stats deve retornar analíticas")]
    public async Task GetStats_ExistingSlug_ReturnsStats()
    {
        var created = await (await _client.PostAsJsonAsync("/api/v1/links",
            new { OriginalUrl = "https://www.stats-test.com" }))
            .Content.ReadFromJsonAsync<LinkEncurtadoDto>();

        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<LinkPulseDbContext>();
            db.Cliques.Add(new Clique
            {
                Id = Guid.NewGuid(),
                IdLink = created!.Id,
                RegistradoEm = DateTimeOffset.UtcNow,
                Referenciador = "https://example.com",
                TipoDispositivo = "Desktop"
            });
            await db.SaveChangesAsync();
        }

        var response = await _client.GetAsync($"/api/v1/links/{created!.Codigo}/stats");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var stats = await response.Content.ReadFromJsonAsync<EstatisticasLinkDto>();
        Assert.NotNull(stats);
        Assert.Equal(created.Codigo, stats!.Codigo);
        Assert.Equal(1, stats.TotalCliques);
        Assert.Equal(30, stats.CliquesPorDia.Count);
        Assert.Equal(1, stats.PrincipaisReferenciadores.Single().Quantidade);
        Assert.Equal("Desktop", stats.DistribuicaoDispositivos.Single().TipoDispositivo);
    }

    [Fact(DisplayName = "GET /api/v1/links/{slug}/stats com slug inexistente deve retornar 404")]
    public async Task GetStats_NonExistingSlug_Returns404()
    {
        var response = await _client.GetAsync("/api/v1/links/slug-nao-existe/stats");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact(DisplayName = "Pastas e etiquetas devem ser criadas, editadas e filtradas")]
    public async Task LinkOrganization_CreateUpdateAndFilter_Works()
    {
        string slug = $"org-{Guid.NewGuid():N}"[..16];
        var createResponse = await _client.PostAsJsonAsync("/api/v1/links", new
        {
            OriginalUrl = "https://www.organization-test.com",
            CustomSlug = slug,
            Folder = "Campanhas",
            Tags = new[] { "Social", "Lançamento" }
        });

        Assert.Equal(HttpStatusCode.Created, createResponse.StatusCode);
        var created = await createResponse.Content.ReadFromJsonAsync<LinkEncurtadoDto>();
        Assert.Equal("Campanhas", created!.Pasta);
        Assert.Equal(["social", "lançamento"], created.Etiquetas);

        var updateResponse = await _client.PatchAsJsonAsync(
            $"/api/v1/links/{slug}/metadata",
            new { Folder = "Arquivo", Tags = new[] { "Evergreen" } });
        Assert.Equal(HttpStatusCode.OK, updateResponse.StatusCode);

        var filtered = await (await _client.GetAsync("/api/v1/links?folder=Arquivo&tag=evergreen"))
            .Content.ReadFromJsonAsync<ResultadoPaginado<LinkEncurtadoDto>>();
        Assert.Contains(filtered!.Itens, link => link.Codigo == slug && link.Etiquetas.SequenceEqual(["evergreen"]));
    }

    [Fact(DisplayName = "GET /api/v1/links/export.csv deve exportar somente os links da sessão")]
    public async Task ExportCsv_ReturnsOwnerLinks()
    {
        string slug = $"csv-{Guid.NewGuid():N}"[..16];
        await _client.PostAsJsonAsync("/api/v1/links", new
        {
            OriginalUrl = "https://www.csv-test.com/path?q=a,b",
            CustomSlug = slug,
            Folder = "Relatórios",
            Tags = new[] { "mensal" }
        });

        var response = await _client.GetAsync("/api/v1/links/export.csv");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("text/csv", response.Content.Headers.ContentType?.MediaType);
        string csv = await response.Content.ReadAsStringAsync();
        Assert.Contains("Slug,URL Original,Pasta,Etiquetas", csv);
        Assert.Contains(slug, csv);
        Assert.Contains("\"https://www.csv-test.com/path?q=a,b\"", csv);
        Assert.Contains("Relatórios", csv);
    }

    [Fact(DisplayName = "Domínio personalizado autorizado deve redirecionar somente no host correto")]
    public async Task CustomDomain_AllowedHost_Redirects()
    {
        string slug = $"domain-{Guid.NewGuid():N}"[..18];
        var response = await _client.PostAsJsonAsync("/api/v1/links", new
        {
            OriginalUrl = "https://www.custom-domain-target.com",
            CustomSlug = slug,
            CustomDomain = "go.example.test"
        });
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);

        using var redirectClient = _factory.CreateClient(
            new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });
        using var request = new HttpRequestMessage(HttpMethod.Get, $"/{slug}");
        request.Headers.Host = "go.example.test";
        var redirect = await redirectClient.SendAsync(request);

        Assert.Equal(HttpStatusCode.Redirect, redirect.StatusCode);
        Assert.Equal("https://www.custom-domain-target.com/", redirect.Headers.Location?.ToString());

        var rejected = await _client.PostAsJsonAsync("/api/v1/links", new
        {
            OriginalUrl = "https://www.rejected-domain.com",
            CustomDomain = "attacker.example"
        });
        Assert.Equal(HttpStatusCode.BadRequest, rejected.StatusCode);
    }

    [Fact(DisplayName = "Estatísticas devem comparar o período selecionado com o anterior")]
    public async Task GetStats_SelectedPeriod_ReturnsComparison()
    {
        var created = await (await _client.PostAsJsonAsync("/api/v1/links",
            new { OriginalUrl = "https://www.period-test.com" }))
            .Content.ReadFromJsonAsync<LinkEncurtadoDto>();

        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<LinkPulseDbContext>();
            db.Cliques.AddRange(
                new Clique { Id = Guid.NewGuid(), IdLink = created!.Id, RegistradoEm = DateTimeOffset.UtcNow, TipoDispositivo = "Desktop" },
                new Clique { Id = Guid.NewGuid(), IdLink = created.Id, RegistradoEm = DateTimeOffset.UtcNow.AddDays(-8), TipoDispositivo = "Desktop" },
                new Clique { Id = Guid.NewGuid(), IdLink = created.Id, RegistradoEm = DateTimeOffset.UtcNow.AddDays(-100), TipoDispositivo = "Mobile" });
            await db.SaveChangesAsync();
        }

        var stats = await (await _client.GetAsync($"/api/v1/links/{created!.Codigo}/stats?days=7"))
            .Content.ReadFromJsonAsync<EstatisticasLinkDto>();

        Assert.Equal(7, stats!.DiasPeriodo);
        Assert.Equal(7, stats.CliquesPorDia.Count);
        Assert.Equal(1, stats.CliquesPeriodo);
        Assert.Equal(1, stats.CliquesPeriodoAnterior);
        Assert.Equal(0, stats.PercentualVariacao);

        var longPeriod = await (await _client.GetAsync($"/api/v1/links/{created.Codigo}/stats?days=180"))
            .Content.ReadFromJsonAsync<EstatisticasLinkDto>();
        Assert.Equal(180, longPeriod!.DiasPeriodo);
        Assert.Equal(3, longPeriod.CliquesPeriodo);

        var allAvailable = await (await _client.GetAsync($"/api/v1/links/{created.Codigo}/stats?days=0"))
            .Content.ReadFromJsonAsync<EstatisticasLinkDto>();
        Assert.True(allAvailable!.TodoHistoricoDisponivel);
        Assert.Equal(3, allAvailable.CliquesPeriodo);
        Assert.InRange(allAvailable.DiasPeriodo, 100, 102);
    }

    [Fact(DisplayName = "PATCH /api/v1/links/{slug}/toggle deve inverter IsActive")]
    public async Task ToggleLink_ChangesIsActive()
    {
        var created = await (await _client.PostAsJsonAsync("/api/v1/links",
            new { OriginalUrl = "https://www.toggle-test.com" }))
            .Content.ReadFromJsonAsync<LinkEncurtadoDto>();

        var toggleResponse = await _client.PatchAsync($"/api/v1/links/{created!.Codigo}/toggle", null);
        Assert.Equal(HttpStatusCode.OK, toggleResponse.StatusCode);

        var toggled = await toggleResponse.Content.ReadFromJsonAsync<LinkEncurtadoDto>();
        Assert.False(toggled!.Ativo);

        var reactivateResponse = await _client.PatchAsync($"/api/v1/links/{created.Codigo}/toggle", null);
        var reactivated = await reactivateResponse.Content.ReadFromJsonAsync<LinkEncurtadoDto>();
        Assert.True(reactivated!.Ativo);
    }

    [Fact(DisplayName = "PATCH expiration com data futura deve retornar 200")]
    public async Task UpdateExpiration_FutureDate_Returns200()
    {
        var created = await (await _client.PostAsJsonAsync("/api/v1/links",
            new { OriginalUrl = "https://www.expiration-test.com" }))
            .Content.ReadFromJsonAsync<LinkEncurtadoDto>();

        var futureDate = DateTimeOffset.UtcNow.AddDays(30);
        var response = await _client.PatchAsJsonAsync(
            $"/api/v1/links/{created!.Codigo}/expiration",
            new { ExpiresAt = futureDate });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var updated = await response.Content.ReadFromJsonAsync<LinkEncurtadoDto>();
        Assert.NotNull(updated!.ExpiraEm);
        Assert.True(updated.ExpiraEm > DateTimeOffset.UtcNow);
    }

    [Fact(DisplayName = "PATCH expiration com data passada deve retornar 400")]
    public async Task UpdateExpiration_PastDate_Returns400()
    {
        var created = await (await _client.PostAsJsonAsync("/api/v1/links",
            new { OriginalUrl = "https://www.expiration-past.com" }))
            .Content.ReadFromJsonAsync<LinkEncurtadoDto>();

        var pastDate = DateTimeOffset.UtcNow.AddDays(-1);
        var response = await _client.PatchAsJsonAsync(
            $"/api/v1/links/{created!.Codigo}/expiration",
            new { ExpiresAt = pastDate });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact(DisplayName = "DELETE /api/v1/links/{slug} deve retornar 204 e remover o link")]
    public async Task DeleteLink_ExistingSlug_Returns204()
    {
        var created = await (await _client.PostAsJsonAsync("/api/v1/links",
            new { OriginalUrl = "https://www.delete-test.com" }))
            .Content.ReadFromJsonAsync<LinkEncurtadoDto>();

        var deleteResponse = await _client.DeleteAsync($"/api/v1/links/{created!.Codigo}");
        Assert.Equal(HttpStatusCode.NoContent, deleteResponse.StatusCode);

        var statsResponse = await _client.GetAsync($"/api/v1/links/{created.Codigo}/stats");
        Assert.Equal(HttpStatusCode.NotFound, statsResponse.StatusCode);
    }

    [Fact(DisplayName = "DELETE /api/v1/links/clear-all deve limpar o banco relacional")]
    public async Task ClearAllLinks_WithConfirmation_RemovesAllLinks()
    {
        await _client.PostAsJsonAsync("/api/v1/links", new { OriginalUrl = "https://www.clear-all-test.com" });

        var deleteResponse = await _client.DeleteAsync("/api/v1/links/clear-all?confirm=true");
        Assert.Equal(HttpStatusCode.NoContent, deleteResponse.StatusCode);

        var list = await (await _client.GetAsync("/api/v1/links"))
            .Content.ReadFromJsonAsync<ResultadoPaginado<LinkEncurtadoDto>>();
        Assert.NotNull(list);
        Assert.Equal(0, list!.TotalItens);
    }

    [Fact(DisplayName = "GET /r/{slug} deve redirecionar para a URL original")]
    public async Task Redirect_ExistingSlug_Redirects()
    {
        var created = await (await _client.PostAsJsonAsync("/api/v1/links",
            new { OriginalUrl = "https://www.redirect-test.com" }))
            .Content.ReadFromJsonAsync<LinkEncurtadoDto>();

        using var noRedirectClient = _factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });

        var response = await noRedirectClient.GetAsync($"/r/{created!.Codigo}");

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.Equal("https://www.redirect-test.com/", response.Headers.Location?.ToString());
    }

    [Fact(DisplayName = "Clique redirecionado deve passar pela caixa de saída durável")]
    public async Task Redirect_ClickOutbox_IsEventuallyProcessed()
    {
        var created = await (await _client.PostAsJsonAsync("/api/v1/links",
            new { OriginalUrl = "https://www.outbox-test.com" }))
            .Content.ReadFromJsonAsync<LinkEncurtadoDto>();
        using var noRedirectClient = _factory.CreateClient(
            new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });

        Assert.Equal(HttpStatusCode.Redirect, (await noRedirectClient.GetAsync($"/r/{created!.Codigo}")).StatusCode);

        EstatisticasLinkDto? stats = null;
        for (int attempt = 0; attempt < 30; attempt++)
        {
            stats = await (await _client.GetAsync($"/api/v1/links/{created.Codigo}/stats"))
                .Content.ReadFromJsonAsync<EstatisticasLinkDto>();
            if (stats?.TotalCliques == 1)
                break;
            await Task.Delay(100);
        }

        Assert.Equal(1, stats?.TotalCliques);
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<LinkPulseDbContext>();
        Assert.False(await db.CliquesPendentes.AnyAsync(click => click.IdLink == created.Id));
    }

    [Fact(DisplayName = "QR Code deve ser identificado e detalhado por dispositivo")]
    public async Task Redirect_WithQrSource_ReportsQrAnalytics()
    {
        var created = await (await _client.PostAsJsonAsync("/api/v1/links",
            new { OriginalUrl = "https://www.qr-analytics-test.com" }))
            .Content.ReadFromJsonAsync<LinkEncurtadoDto>();
        using var noRedirectClient = _factory.CreateClient(
            new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });
        noRedirectClient.DefaultRequestHeaders.UserAgent.ParseAdd("Mozilla/5.0 Mobile");

        var response = await noRedirectClient.GetAsync($"/r/{created!.Codigo}?source=qr");
        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);

        EstatisticasLinkDto? stats = null;
        for (int attempt = 0; attempt < 30; attempt++)
        {
            stats = await (await _client.GetAsync($"/api/v1/links/{created.Codigo}/stats"))
                .Content.ReadFromJsonAsync<EstatisticasLinkDto>();
            if (stats?.TotalCliques == 1)
                break;
            await Task.Delay(100);
        }

        Assert.Equal(1, stats?.DistribuicaoOrigensAcesso.Single(item => item.Origem == "qr").Quantidade);
        Assert.Equal("Mobile", stats?.DistribuicaoDispositivosQr.Single().TipoDispositivo);
        Assert.Equal(1, stats?.DistribuicaoDispositivosQr.Single().Quantidade);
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

    [Theory(DisplayName = "Caminhos sensíveis devem responder 404 sem revelar o caminho")]
    [InlineData("/.env")]
    [InlineData("/.env.production")]
    [InlineData("/.git/config")]
    [InlineData("/appsettings.json")]
    [InlineData("/LinkPulse.Server/appsettings.Development.json")]
    [InlineData("/.linkpulse/data-protection-keys/key.xml")]
    [InlineData("/secrets/private.key")]
    [InlineData("/node_modules/package/index.js")]
    [InlineData("/%252e%252e%252f.env")]
    [InlineData("/..%2fappsettings.json")]
    public async Task SensitivePaths_Return404WithoutReflection(string path)
    {
        using var client = _factory.CreateClient();
        var response = await client.GetAsync(path);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Empty(await response.Content.ReadAsStringAsync());
        Assert.Equal("no-store", response.Headers.CacheControl?.ToString());
    }

    [Fact(DisplayName = "Corpos maiores que 64 KB devem ser rejeitados antes da desserialização")]
    public async Task OversizedBody_Returns413()
    {
        string payload = $"{{\"originalUrl\":\"https://example.com/{new string('a', 70_000)}\"}}";
        using var content = new StringContent(payload, Encoding.UTF8, "application/json");

        var response = await _client.PostAsync("/api/v1/links", content);

        Assert.Equal(HttpStatusCode.RequestEntityTooLarge, response.StatusCode);
    }

    [Fact(DisplayName = "Fuzzing de JSON malformado não deve causar resposta 5xx")]
    public async Task MalformedJsonFuzzing_NeverReturns5xx()
    {
        var payloads = new List<string>
        {
            string.Empty, "{", "[", "null", "[]", "{}", "{\"originalUrl\":", "{\"originalUrl\":null}",
            "{\"originalUrl\":true}", "{\"originalUrl\":[]}", "{\"originalUrl\":\"\\uD800\"}"
        };
        const string alphabet = "{}[],:\\\"abcdefghijklmnopqrstuvwxyzABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789 ";
        var random = new Random(0x1A2B3C4D);
        for (int sample = 0; sample < 80; sample++)
        {
            int length = random.Next(0, 512);
            payloads.Add(new string(
                Enumerable.Range(0, length).Select(_ => alphabet[random.Next(alphabet.Length)]).ToArray()));
        }

        foreach (string payload in payloads)
        {
            using var content = new StringContent(payload, Encoding.UTF8, "application/json");
            var response = await _client.PostAsync("/api/v1/links", content);
            Assert.True(
                (int)response.StatusCode < 500,
                $"O payload de tamanho {payload.Length} causou HTTP {(int)response.StatusCode}.");
        }
    }

    [Fact(DisplayName = "Preferência de privacidade deve impedir a gravação do clique")]
    public async Task Redirect_WithDnt_DoesNotRecordAnalytics()
    {
        var created = await (await _client.PostAsJsonAsync("/api/v1/links",
            new { OriginalUrl = "https://www.privacy-signal-test.com" }))
            .Content.ReadFromJsonAsync<LinkEncurtadoDto>();
        using var noRedirectClient = _factory.CreateClient(
            new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });
        noRedirectClient.DefaultRequestHeaders.Add("DNT", "1");

        Assert.Equal(HttpStatusCode.Redirect, (await noRedirectClient.GetAsync($"/r/{created!.Codigo}")).StatusCode);
        await Task.Delay(200);

        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<LinkPulseDbContext>();
        Assert.False(await db.CliquesPendentes.AnyAsync(click => click.IdLink == created.Id));
        Assert.False(await db.Cliques.AnyAsync(click => click.IdLink == created.Id));
    }

    [Fact(DisplayName = "Analytics deve persistir somente origem e categoria do dispositivo")]
    public async Task Redirect_MinimizesAnalyticsData()
    {
        var created = await (await _client.PostAsJsonAsync("/api/v1/links",
            new { OriginalUrl = "https://www.minimized-analytics-test.com" }))
            .Content.ReadFromJsonAsync<LinkEncurtadoDto>();
        using var noRedirectClient = _factory.CreateClient(
            new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });
        noRedirectClient.DefaultRequestHeaders.Referrer =
            new Uri("https://referrer.example/private/path?access_token=must-not-be-stored");
        noRedirectClient.DefaultRequestHeaders.UserAgent.ParseAdd("Mozilla/5.0 (private-device-details) Mobile");

        Assert.Equal(HttpStatusCode.Redirect, (await noRedirectClient.GetAsync($"/r/{created!.Codigo}")).StatusCode);

        string? referrer = null;
        string? deviceType = null;
        for (int attempt = 0; attempt < 30; attempt++)
        {
            using var scope = _factory.Services.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<LinkPulseDbContext>();
            var click = await db.Cliques.AsNoTracking().FirstOrDefaultAsync(item => item.IdLink == created.Id);
            var pending = click is null
                ? await db.CliquesPendentes.AsNoTracking().FirstOrDefaultAsync(item => item.IdLink == created.Id)
                : null;
            if (click is not null || pending is not null)
            {
                referrer = click?.Referenciador ?? pending?.Referenciador;
                deviceType = click?.TipoDispositivo ?? pending?.TipoDispositivo;
                break;
            }
            await Task.Delay(100);
        }

        Assert.Equal("https://referrer.example", referrer);
        Assert.Equal("Mobile", deviceType);
    }

    [Fact(DisplayName = "Endpoint de privacidade deve informar retenção e minimização")]
    public async Task PrivacyEndpoint_ReturnsTechnicalControls()
    {
        using var client = _factory.CreateClient();
        var response = await client.GetAsync("/api/v1/privacidade");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        string body = await response.Content.ReadAsStringAsync();
        Assert.Contains("diasRetencaoAnalytics", body);
        Assert.Contains("User-Agent completo", body);
    }

    private static async Task CreateAnonymousSessionAsync(HttpClient client)
    {
        await SetCsrfHeaderAsync(client);
        var response = await client.PostAsync("/api/v1/auth/session", null);
        response.EnsureSuccessStatusCode();

        /* O token CSRF deve acompanhar a nova identidade da sessão. */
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
    private sealed record SessionResponse(bool Authenticated, bool IsGuest, string? Email);
    private sealed record RegistrationResponse(string Email, string RecoveryCode);
}
