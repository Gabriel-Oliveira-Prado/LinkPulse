using LinkPulse.Server.Data;
using LinkPulse.Server.Dtos;
using LinkPulse.Server.Models;
using LinkPulse.Server.Security;
using LinkPulse.Server.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.OpenApi.Models;
using Swashbuckle.AspNetCore.Swagger;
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
        await CriarSessaoVisitante(_client);
    }

    public Task DisposeAsync()
    {
        _client.Dispose();
        return Task.CompletedTask;
    }

    [Theory]
    [InlineData("/api/v1/auth/csrf", OperationType.Get, false, false)]
    [InlineData("/api/v1/auth/session", OperationType.Post, false, true)]
    [InlineData("/api/v1/auth/session", OperationType.Get, true, false)]
    [InlineData("/api/v1/auth/login", OperationType.Post, true, true)]
    [InlineData("/api/v1/privacidade", OperationType.Get, false, false)]
    [InlineData("/api/v1/links", OperationType.Get, true, false)]
    [InlineData("/api/v1/links", OperationType.Post, true, true)]
    [InlineData("/api/v1/links/{codigo}/toggle", OperationType.Patch, true, true)]
    [InlineData("/api/v1/links/{codigo}", OperationType.Delete, true, true)]
    [InlineData("/api/v1/auth/account", OperationType.Delete, true, true)]
    public void Swagger_DocumentaCookieECsrfPorOperacao(
        string caminho, OperationType metodo, bool exigeSessao, bool exigeCsrf)
    {
        var documento = _factory.Services.GetRequiredService<ISwaggerProvider>().GetSwagger("v1");
        var cookie = documento.Components.SecuritySchemes[DefinicoesSessaoAnonima.EsquemaAutenticacao];
        Assert.Equal(SecuritySchemeType.ApiKey, cookie.Type);
        Assert.Equal(ParameterLocation.Cookie, cookie.In);
        Assert.Equal(DefinicoesSessaoAnonima.NomeCookie, cookie.Name);

        var operacao = documento.Paths[caminho].Operations[metodo];
        Assert.Equal(exigeSessao, operacao.Security.Any(requisito =>
            requisito.Keys.Any(esquema => esquema.Reference.Id == DefinicoesSessaoAnonima.EsquemaAutenticacao)));
        if (exigeSessao)
            Assert.True(operacao.Responses.ContainsKey("401"));
        if (caminho == "/api/v1/auth/account")
            Assert.True(operacao.Responses.ContainsKey("403"));

        var parametrosCsrf = operacao.Parameters.Where(parametro => parametro.Name == "X-CSRF-TOKEN");
        if (exigeCsrf)
        {
            var csrf = Assert.Single(parametrosCsrf);
            Assert.Equal(ParameterLocation.Header, csrf.In);
            Assert.True(csrf.Required);
        }
        else
        {
            Assert.Empty(parametrosCsrf);
        }
    }

    [Fact(DisplayName = "POST /api/v1/links deve criar link e retornar 201")]
    public async Task CreateLink_ValidRequest_Returns201()
    {
        var payload = new { UrlOriginal = "https://www.example.com" };

        var response = await _client.PostAsJsonAsync("/api/v1/links", payload);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);

        var body = await response.Content.ReadFromJsonAsync<LinkEncurtadoDTO>();
        Assert.NotNull(body);
        Assert.Equal("https://www.example.com", body!.UrlOriginal);
        Assert.NotEmpty(body.Codigo);
        Assert.True(body.Ativo);
    }

    [Fact(DisplayName = "POST /api/v1/links com URL inválida deve retornar 400")]
    public async Task CreateLink_InvalidUrl_Returns400()
    {
        var payload = new { UrlOriginal = "not-a-url" };

        var response = await _client.PostAsJsonAsync("/api/v1/links", payload);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact(DisplayName = "POST /api/v1/links com slug customizado deve retornar slug exato")]
    public async Task CreateLink_CustomSlug_ReturnsExactSlug()
    {
        var payload = new { UrlOriginal = "https://www.github.com", CodigoPersonalizado = "meu-slug" };

        var response = await _client.PostAsJsonAsync("/api/v1/links", payload);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);

        var body = await response.Content.ReadFromJsonAsync<LinkEncurtadoDTO>();
        Assert.Equal("meu-slug", body!.Codigo);
    }

    [Fact(DisplayName = "POST /api/v1/links com slug duplicado deve retornar 409")]
    public async Task CreateLink_DuplicateSlug_Returns409()
    {
        var payload = new { UrlOriginal = "https://www.example.com", CodigoPersonalizado = "slug-duplicado" };

        await _client.PostAsJsonAsync("/api/v1/links", payload);

        var response = await _client.PostAsJsonAsync("/api/v1/links", payload);

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<ProblemDetails>();
        Assert.Equal("Código em uso", problem!.Title);
    }

    [Fact(DisplayName = "Visitante deve poder manter no máximo três links")]
    public async Task CreateLink_GuestLimit_Returns409OnFourthLink()
    {
        for (int indice = 0; indice < 3; indice++)
        {
            using var response = await _client.PostAsJsonAsync(
                "/api/v1/links",
                new
                {
                    UrlOriginal = $"https://limite-visitante-{indice}.example.com",
                    CodigoPersonalizado = $"limite-{Guid.NewGuid():N}"[..18]
                });
            Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        }

        using var respostaLimite = await _client.PostAsJsonAsync(
            "/api/v1/links",
            new
            {
                UrlOriginal = "https://quarto-link.example.com",
                CodigoPersonalizado = $"limite-{Guid.NewGuid():N}"[..18]
            });

        Assert.Equal(HttpStatusCode.Conflict, respostaLimite.StatusCode);
        var problema = await respostaLimite.Content.ReadFromJsonAsync<ProblemDetails>();
        Assert.Equal("Limite de links atingido", problema!.Title);
        Assert.Equal("limite_links_visitante", problema.Extensions["codigo"]?.ToString());
        Assert.Equal("3", problema.Extensions["limite"]?.ToString());

        var links = await (await _client.GetAsync("/api/v1/links?tamanhoPagina=50"))
            .Content.ReadFromJsonAsync<ResultadoPaginadoDTO<LinkEncurtadoDTO>>();
        Assert.Equal(3, links!.TotalItens);
    }

    [Fact(DisplayName = "Excluir um link de visitante deve liberar uma vaga")]
    public async Task CreateLink_GuestDeletesOne_CanCreateAgain()
    {
        LinkEncurtadoDTO? primeiroLink = null;
        for (int indice = 0; indice < 3; indice++)
        {
            var criado = await (await _client.PostAsJsonAsync(
                "/api/v1/links",
                new
                {
                    UrlOriginal = $"https://vaga-visitante-{indice}.example.com",
                    CodigoPersonalizado = $"vaga-{Guid.NewGuid():N}"[..16]
                })).Content.ReadFromJsonAsync<LinkEncurtadoDTO>();
            primeiroLink ??= criado;
        }

        using var exclusao = await _client.DeleteAsync($"/api/v1/links/{primeiroLink!.Codigo}");
        Assert.Equal(HttpStatusCode.NoContent, exclusao.StatusCode);

        using var novaCriacao = await _client.PostAsJsonAsync(
            "/api/v1/links",
            new
            {
                UrlOriginal = "https://vaga-liberada.example.com",
                CodigoPersonalizado = $"vaga-{Guid.NewGuid():N}"[..16]
            });
        Assert.Equal(HttpStatusCode.Created, novaCriacao.StatusCode);

        var links = await (await _client.GetAsync("/api/v1/links?tamanhoPagina=50"))
            .Content.ReadFromJsonAsync<ResultadoPaginadoDTO<LinkEncurtadoDTO>>();
        Assert.Equal(3, links!.TotalItens);
    }

    [Fact(DisplayName = "Conta deve poder manter mais de três links")]
    public async Task CreateLink_Account_CanExceedGuestLimit()
    {
        await CriarConta(_client);

        for (int indice = 0; indice < 5; indice++)
        {
            using var response = await _client.PostAsJsonAsync(
                "/api/v1/links",
                new
                {
                    UrlOriginal = $"https://conta-sem-limite-{indice}.example.com",
                    CodigoPersonalizado = $"conta-{Guid.NewGuid():N}"[..17]
                });
            Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        }

        var links = await (await _client.GetAsync("/api/v1/links?tamanhoPagina=50"))
            .Content.ReadFromJsonAsync<ResultadoPaginadoDTO<LinkEncurtadoDTO>>();
        Assert.Equal(5, links!.TotalItens);
    }

    [Fact(DisplayName = "Criações simultâneas de visitante devem respeitar o limite atômico")]
    public async Task CreateLink_GuestConcurrentRequests_CreateExactlyThree()
    {
        var requisicoes = Enumerable.Range(0, 8)
            .Select(indice => _client.PostAsJsonAsync(
                "/api/v1/links",
                new
                {
                    UrlOriginal = $"https://concorrencia-{indice}.example.com",
                    CodigoPersonalizado = $"conc-{Guid.NewGuid():N}"[..16]
                }))
            .ToArray();

        HttpResponseMessage[] respostas = await Task.WhenAll(requisicoes);
        try
        {
            Assert.Equal(3, respostas.Count(response => response.StatusCode == HttpStatusCode.Created));
            Assert.Equal(5, respostas.Count(response => response.StatusCode == HttpStatusCode.Conflict));
            Assert.All(
                respostas,
                response => Assert.Contains(
                    response.StatusCode,
                    new[] { HttpStatusCode.Created, HttpStatusCode.Conflict }));
        }
        finally
        {
            foreach (HttpResponseMessage resposta in respostas)
                resposta.Dispose();
        }

        var links = await (await _client.GetAsync("/api/v1/links?tamanhoPagina=50"))
            .Content.ReadFromJsonAsync<ResultadoPaginadoDTO<LinkEncurtadoDTO>>();
        Assert.Equal(3, links!.TotalItens);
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
        await AtualizarCabecalhoCsrf(client);

        var response = await client.PostAsync("/api/v1/auth/session", null);

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.Contains(
            response.Headers.GetValues("Set-Cookie"),
            cookie => cookie.Contains("LinkPulse.AnonymousSession=", StringComparison.Ordinal) &&
                      cookie.Contains("httponly", StringComparison.OrdinalIgnoreCase) &&
                      cookie.Contains("samesite=strict", StringComparison.OrdinalIgnoreCase));

        await AtualizarCabecalhoCsrf(client);
        var sessao = await (await client.GetAsync("/api/v1/auth/session"))
            .Content.ReadFromJsonAsync<SessionResponse>();
        Assert.True(sessao!.Autenticado);
        Assert.True(sessao.Visitante);
        Assert.Equal(3, sessao.LimiteLinks);
        Assert.InRange(sessao.RetencaoAnalyticsDias!.Value, 1, 180);
    }

    [Fact(DisplayName = "Rotas exclusivas de conta devem recusar sessão visitante")]
    public async Task AccountOnlyRoutes_GuestSession_Returns403()
    {
        var changePasswordResponse = await _client.PostAsJsonAsync(
            "/api/v1/auth/change-password",
            new { SenhaAtual = "guest-password-123", NovaSenha = "new-guest-password-123" });
        var revokeSessionsResponse = await _client.PostAsync("/api/v1/auth/revoke-sessions", null);
        using var deleteAccountRequest = new HttpRequestMessage(HttpMethod.Delete, "/api/v1/auth/account")
        {
            Content = JsonContent.Create(new { Senha = "guest-password-123", Confirmar = true })
        };
        var deleteAccountResponse = await _client.SendAsync(deleteAccountRequest);

        Assert.Equal(HttpStatusCode.Forbidden, changePasswordResponse.StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, revokeSessionsResponse.StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, deleteAccountResponse.StatusCode);
    }

    [Fact(DisplayName = "Cada sessão anônima deve acessar somente os próprios links")]
    public async Task AnonymousSessions_IsolateLinkOwnership()
    {
        using var ownerClient = _factory.CreateClient();
        using var otherClient = _factory.CreateClient();
        await CriarSessaoVisitante(ownerClient);
        await CriarSessaoVisitante(otherClient);

        string slug = $"own-{Guid.NewGuid():N}"[..16];
        var createResponse = await ownerClient.PostAsJsonAsync(
            "/api/v1/links",
            new { UrlOriginal = "https://www.ownership-test.com", CodigoPersonalizado = slug });
        Assert.Equal(HttpStatusCode.Created, createResponse.StatusCode);

        var otherList = await (await otherClient.GetAsync("/api/v1/links"))
            .Content.ReadFromJsonAsync<ResultadoPaginadoDTO<LinkEncurtadoDTO>>();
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
            new { UrlOriginal = "https://www.before-account.com", CodigoPersonalizado = firstSlug })).StatusCode);

        var registerResponse = await _client.PostAsJsonAsync(
            "/api/v1/auth/register",
            new { Email = email, Senha = password });
        Assert.Equal(HttpStatusCode.Created, registerResponse.StatusCode);
        await AtualizarCabecalhoCsrf(_client);

        var accountSession = await (await _client.GetAsync("/api/v1/auth/session"))
            .Content.ReadFromJsonAsync<SessionResponse>();
        Assert.False(accountSession!.Visitante);
        Assert.Equal(email, accountSession.Email);
        Assert.Null(accountSession.LimiteLinks);
        Assert.Null(accountSession.RetencaoAnalyticsDias);

        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<LinkPulseDbContext>();
            var account = await db.Usuarios.SingleAsync(item => item.EmailNormalizado == email.ToUpperInvariant());
            var firstLink = await db.LinksEncurtados.SingleAsync(item => item.Codigo == firstSlug);
            Assert.NotEqual(password, account.HashSenha);
            Assert.True(account.HashSenha!.Length > password.Length);
            Assert.Equal(account.Id, firstLink.IdUsuario);
        }

        Assert.Equal(HttpStatusCode.NoContent, (await _client.PostAsync("/api/v1/auth/logout", null)).StatusCode);
        await AtualizarCabecalhoCsrf(_client);

        var guestSession = await (await _client.GetAsync("/api/v1/auth/session"))
            .Content.ReadFromJsonAsync<SessionResponse>();
        Assert.True(guestSession!.Visitante);
        Assert.Equal(3, guestSession.LimiteLinks);
        Assert.InRange(guestSession.RetencaoAnalyticsDias!.Value, 1, 180);

        var guestList = await (await _client.GetAsync("/api/v1/links"))
            .Content.ReadFromJsonAsync<ResultadoPaginadoDTO<LinkEncurtadoDTO>>();
        Assert.DoesNotContain(guestList!.Itens, link => link.Codigo == firstSlug);

        Assert.Equal(HttpStatusCode.Created, (await _client.PostAsJsonAsync(
            "/api/v1/links",
            new { UrlOriginal = "https://www.after-logout.com", CodigoPersonalizado = secondSlug })).StatusCode);

        Assert.Equal(HttpStatusCode.NoContent, (await _client.PostAsJsonAsync(
            "/api/v1/auth/login",
            new { Email = email.ToUpperInvariant(), Senha = password })).StatusCode);
        await AtualizarCabecalhoCsrf(_client);

        var accountLinks = await (await _client.GetAsync("/api/v1/links?tamanhoPagina=50"))
            .Content.ReadFromJsonAsync<ResultadoPaginadoDTO<LinkEncurtadoDTO>>();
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
            new { Email = "conta-inexistente@example.com", Senha = "senha-incorreta" });

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        var session = await (await _client.GetAsync("/api/v1/auth/session"))
            .Content.ReadFromJsonAsync<SessionResponse>();
        Assert.True(session!.Visitante);
    }

    [Fact(DisplayName = "Contas diferentes não devem visualizar nem alterar links umas das outras")]
    public async Task Accounts_IsolateLinkOwnership()
    {
        using var ownerClient = _factory.CreateClient();
        using var otherClient = _factory.CreateClient();
        await CriarSessaoVisitante(ownerClient);
        await CriarSessaoVisitante(otherClient);

        string ownerEmail = $"owner_{Guid.NewGuid():N}@example.com";
        string otherEmail = $"other_{Guid.NewGuid():N}@example.com";
        const string password = "isolated-password-123";
        Assert.Equal(HttpStatusCode.Created, (await ownerClient.PostAsJsonAsync(
            "/api/v1/auth/register", new { Email = ownerEmail, Senha = password })).StatusCode);
        Assert.Equal(HttpStatusCode.Created, (await otherClient.PostAsJsonAsync(
            "/api/v1/auth/register", new { Email = otherEmail, Senha = password })).StatusCode);
        await AtualizarCabecalhoCsrf(ownerClient);
        await AtualizarCabecalhoCsrf(otherClient);

        string slug = $"private-{Guid.NewGuid():N}"[..19];
        Assert.Equal(HttpStatusCode.Created, (await ownerClient.PostAsJsonAsync(
            "/api/v1/links",
            new { UrlOriginal = "https://www.private-account-link.com", CodigoPersonalizado = slug })).StatusCode);

        Assert.Equal(HttpStatusCode.NotFound, (await otherClient.GetAsync($"/api/v1/links/{slug}/stats")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await otherClient.PatchAsync($"/api/v1/links/{slug}/toggle", null)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await otherClient.DeleteAsync($"/api/v1/links/{slug}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await otherClient.PatchAsJsonAsync(
            $"/api/v1/links/{slug}/metadata", new { Pasta = "alterada" })).StatusCode);
        var lista = await otherClient.GetFromJsonAsync<ResultadoPaginadoDTO<LinkEncurtadoDTO>>("/api/v1/links");
        Assert.DoesNotContain(lista!.Itens, link => link.Codigo == slug);
        string csv = await otherClient.GetStringAsync("/api/v1/links/export.csv");
        Assert.DoesNotContain(slug, csv);
        Assert.DoesNotContain("private-account-link.com", csv);
        Assert.Equal(HttpStatusCode.OK, (await ownerClient.GetAsync($"/api/v1/links/{slug}/stats")).StatusCode);
    }

    [Fact(DisplayName = "Endpoints de conta devem rejeitar escrita sem CSRF")]
    public async Task AccountMutation_WithoutCsrf_Returns400()
    {
        using var client = _factory.CreateClient();
        await CriarSessaoVisitante(client);
        client.DefaultRequestHeaders.Remove("X-CSRF-TOKEN");

        var response = await client.PostAsJsonAsync(
            "/api/v1/auth/register",
            new { Email = $"csrf_{Guid.NewGuid():N}@example.com", Senha = "csrf-password-123" });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact(DisplayName = "Cadastro simultâneo deve permitir somente uma conta com o mesmo e-mail")]
    public async Task Register_ConcurrentDuplicateEmail_AllowsOnlyOne()
    {
        using var firstClient = _factory.CreateClient();
        using var secondClient = _factory.CreateClient();
        await CriarSessaoVisitante(firstClient);
        await CriarSessaoVisitante(secondClient);
        string email = $"race_{Guid.NewGuid():N}@example.com";

        var responses = await Task.WhenAll(
            firstClient.PostAsJsonAsync("/api/v1/auth/register", new { Email = email, Senha = "concurrency-password-123" }),
            secondClient.PostAsJsonAsync("/api/v1/auth/register", new { Email = email, Senha = "concurrency-password-123" }));

        Assert.Single(responses, response => response.StatusCode == HttpStatusCode.Created);
        var conflict = Assert.Single(
            responses,
            response => response.StatusCode == HttpStatusCode.Conflict);
        var problem = await conflict.Content.ReadFromJsonAsync<ProblemDetails>();
        Assert.Equal("Este e-mail já está cadastrado.", problem!.Detail);
    }

    [Fact(DisplayName = "Cadastro simultâneo da mesma sessão deve vincular somente uma conta")]
    public async Task Register_ConcurrentSameSession_AllowsOnlyOneAccount()
    {
        using var client = _factory.CreateClient();
        await CriarSessaoVisitante(client);

        var responses = await Task.WhenAll(
            client.PostAsJsonAsync(
                "/api/v1/auth/register",
                new { Email = $"session-a_{Guid.NewGuid():N}@example.com", Senha = "concurrency-password-123" }),
            client.PostAsJsonAsync(
                "/api/v1/auth/register",
                new { Email = $"session-b_{Guid.NewGuid():N}@example.com", Senha = "concurrency-password-123" }));

        Assert.Single(responses, response => response.StatusCode == HttpStatusCode.Created);
        var conflict = Assert.Single(
            responses,
            response => response.StatusCode == HttpStatusCode.Conflict);
        var problem = await conflict.Content.ReadFromJsonAsync<ProblemDetails>();
        Assert.Equal("Esta sessão já está vinculada a uma conta.", problem!.Detail);
    }

    [Fact(DisplayName = "Cadastro deve rejeitar e-mail inválido")]
    public async Task Register_InvalidEmail_Returns400()
    {
        using var client = _factory.CreateClient();
        await CriarSessaoVisitante(client);

        var response = await client.PostAsJsonAsync(
            "/api/v1/auth/register",
            new { Email = "email-invalido", Senha = "valid-password-123" });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact(DisplayName = "Cinco senhas incorretas devem bloquear temporariamente a conta")]
    public async Task Login_RepeatedFailures_LocksAccount()
    {
        using var client = _factory.CreateClient();
        await CriarSessaoVisitante(client);
        string email = $"locked_{Guid.NewGuid():N}@example.com";
        const string password = "correct-password-123";
        await client.PostAsJsonAsync("/api/v1/auth/register", new { Email = email, Senha = password });
        await AtualizarCabecalhoCsrf(client);
        await client.PostAsync("/api/v1/auth/logout", null);
        await AtualizarCabecalhoCsrf(client);

        HttpResponseMessage? lastFailure = null;
        for (int attempt = 0; attempt < 5; attempt++)
        {
            lastFailure = await client.PostAsJsonAsync(
                "/api/v1/auth/login",
                new { Email = email, Senha = "incorrect-password" });
        }

        Assert.Equal(HttpStatusCode.TooManyRequests, lastFailure!.StatusCode);
        Assert.Equal(HttpStatusCode.TooManyRequests, (await client.PostAsJsonAsync(
            "/api/v1/auth/login",
            new { Email = email, Senha = password })).StatusCode);
    }

    [Fact(DisplayName = "Código de recuperação deve redefinir senha e ser rotacionado")]
    public async Task RecoveryCode_ResetsPasswordAndRotates()
    {
        using var client = _factory.CreateClient();
        await CriarSessaoVisitante(client);
        string email = $"recover_{Guid.NewGuid():N}@example.com";
        const string originalPassword = "original-password-123";
        const string replacementPassword = "replacement-password-123";

        var registration = await (await client.PostAsJsonAsync(
            "/api/v1/auth/register",
            new { Email = email, Senha = originalPassword }))
            .Content.ReadFromJsonAsync<RegistrationResponse>();
        Assert.False(string.IsNullOrWhiteSpace(registration!.CodigoRecuperacao));

        await AtualizarCabecalhoCsrf(client);
        await client.PostAsync("/api/v1/auth/logout", null);
        await AtualizarCabecalhoCsrf(client);

        var recoveryResponse = await client.PostAsJsonAsync(
            "/api/v1/auth/recover",
            new { Email = email, CodigoRecuperacao = registration.CodigoRecuperacao, NovaSenha = replacementPassword });
        Assert.Equal(HttpStatusCode.OK, recoveryResponse.StatusCode);
        var recovered = await recoveryResponse.Content.ReadFromJsonAsync<RegistrationResponse>();
        Assert.NotEqual(registration.CodigoRecuperacao, recovered!.CodigoRecuperacao);

        await AtualizarCabecalhoCsrf(client);
        await client.PostAsync("/api/v1/auth/logout", null);
        await AtualizarCabecalhoCsrf(client);
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.PostAsJsonAsync(
            "/api/v1/auth/recover",
            new { Email = email, CodigoRecuperacao = registration.CodigoRecuperacao, NovaSenha = "another-password-123" })).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await client.PostAsJsonAsync(
            "/api/v1/auth/login",
            new { Email = email, Senha = replacementPassword })).StatusCode);
    }

    [Fact(DisplayName = "Link por e-mail deve redefinir a senha uma única vez")]
    public async Task PasswordResetEmail_ResetsPasswordOnlyOnce()
    {
        using var client = _factory.CreateClient();
        await CriarSessaoVisitante(client);
        string email = $"mail-reset-{Guid.NewGuid():N}@example.com";
        const string originalPassword = "email-original-password-123";
        const string replacementPassword = "email-replacement-password-123";

        Assert.Equal(HttpStatusCode.Created, (await client.PostAsJsonAsync(
            "/api/v1/auth/register",
            new { Email = email, Senha = originalPassword })).StatusCode);
        await AtualizarCabecalhoCsrf(client);
        await client.PostAsync("/api/v1/auth/logout", null);
        await AtualizarCabecalhoCsrf(client);

        Assert.Equal(HttpStatusCode.Accepted, (await client.PostAsJsonAsync(
            "/api/v1/auth/forgot-password",
            new { Email = email })).StatusCode);
        Assert.True(_factory.EmissorEmail.TryTakeToken(email, out string token));

        var resetResponse = await client.PostAsJsonAsync(
            "/api/v1/auth/reset-password",
            new { Token = token, NovaSenha = replacementPassword });
        Assert.Equal(HttpStatusCode.OK, resetResponse.StatusCode);
        var resetResult = await resetResponse.Content.ReadFromJsonAsync<RegistrationResponse>();
        Assert.False(string.IsNullOrWhiteSpace(resetResult!.CodigoRecuperacao));

        await AtualizarCabecalhoCsrf(client);
        await client.PostAsync("/api/v1/auth/logout", null);
        await AtualizarCabecalhoCsrf(client);
        Assert.Equal(HttpStatusCode.BadRequest, (await client.PostAsJsonAsync(
            "/api/v1/auth/reset-password",
            new { Token = token, NovaSenha = "another-email-password-123" })).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await client.PostAsJsonAsync(
            "/api/v1/auth/login",
            new { Email = email, Senha = replacementPassword })).StatusCode);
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
        await CriarSessaoVisitante(firstClient);
        await CriarSessaoVisitante(secondClient);
        string email = $"stamp_{Guid.NewGuid():N}@example.com";
        const string originalPassword = "stamp-password-123";

        await firstClient.PostAsJsonAsync("/api/v1/auth/register", new { Email = email, Senha = originalPassword });
        await AtualizarCabecalhoCsrf(firstClient);
        await secondClient.PostAsJsonAsync("/api/v1/auth/login", new { Email = email, Senha = originalPassword });
        await AtualizarCabecalhoCsrf(secondClient);

        Assert.Equal(HttpStatusCode.NoContent, (await firstClient.PostAsJsonAsync(
            "/api/v1/auth/change-password",
            new { SenhaAtual = originalPassword, NovaSenha = "new-stamp-password-123" })).StatusCode);
        await AtualizarCabecalhoCsrf(firstClient);

        Assert.Equal(HttpStatusCode.Unauthorized, (await secondClient.GetAsync("/api/v1/auth/session")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await firstClient.GetAsync("/api/v1/auth/session")).StatusCode);
    }

    [Fact(DisplayName = "Exclusão de conta deve apagar seus links e analytics")]
    public async Task DeleteAccount_RemovesOwnedData()
    {
        using var client = _factory.CreateClient();
        await CriarSessaoVisitante(client);
        string email = $"delete_{Guid.NewGuid():N}@example.com";
        const string password = "delete-password-123";
        string slug = $"gone-{Guid.NewGuid():N}"[..17];

        await client.PostAsJsonAsync("/api/v1/auth/register", new { Email = email, Senha = password });
        await AtualizarCabecalhoCsrf(client);
        await client.PostAsJsonAsync(
            "/api/v1/links",
            new { UrlOriginal = "https://www.deleted-account.com", CodigoPersonalizado = slug });

        using var request = new HttpRequestMessage(HttpMethod.Delete, "/api/v1/auth/account")
        {
            Content = JsonContent.Create(new { Senha = password, Confirmar = true })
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
        await CriarSessaoVisitante(client);
        client.DefaultRequestHeaders.Remove("X-CSRF-TOKEN");

        var response = await client.PostAsJsonAsync(
            "/api/v1/links",
            new { UrlOriginal = "https://www.csrf-test.com" });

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
    public async Task GetLinks_ReturnsResultadoPaginadoDTO()
    {
        for (int i = 1; i <= 3; i++)
            await _client.PostAsJsonAsync("/api/v1/links", new { UrlOriginal = $"https://example{i}.com" });

        var response = await _client.GetAsync("/api/v1/links?pagina=1&tamanhoPagina=2");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var body = await response.Content.ReadFromJsonAsync<ResultadoPaginadoDTO<LinkEncurtadoDTO>>();
        Assert.NotNull(body);
        Assert.Equal(2, body!.Itens.Count);
        Assert.True(body.TotalItens >= 3);
    }

    [Fact(DisplayName = "GET /api/v1/links/{slug}/stats deve retornar analíticas")]
    public async Task GetStats_ExistingSlug_ReturnsStats()
    {
        await CriarConta(_client);

        var created = await (await _client.PostAsJsonAsync("/api/v1/links",
            new { UrlOriginal = "https://www.stats-test.com" }))
            .Content.ReadFromJsonAsync<LinkEncurtadoDTO>();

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

        var stats = await response.Content.ReadFromJsonAsync<EstatisticasLinkDTO>();
        Assert.NotNull(stats);
        Assert.Equal(created.Codigo, stats!.Codigo);
        Assert.Equal(1, stats.TotalCliques);
        Assert.Equal(30, stats.CliquesPorDia.Count);
        Assert.Equal(1, stats.PrincipaisReferenciadores.Single().Quantidade);
        Assert.Equal("Desktop", stats.DistribuicaoDispositivos.Single().TipoDispositivo);
    }

    [Fact(DisplayName = "Visitante deve acessar o analytics do próprio link")]
    public async Task GetStats_GuestSession_ReturnsOwnLinkStats()
    {
        var created = await (await _client.PostAsJsonAsync(
            "/api/v1/links",
            new { UrlOriginal = "https://www.guest-stats-test.com" }))
            .Content.ReadFromJsonAsync<LinkEncurtadoDTO>();

        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<LinkPulseDbContext>();
            db.Cliques.Add(new Clique
            {
                Id = Guid.NewGuid(),
                IdLink = created!.Id,
                RegistradoEm = DateTimeOffset.UtcNow,
                Referenciador = "https://visitante.example.com",
                TipoDispositivo = "Mobile"
            });
            await db.SaveChangesAsync();
        }

        var response = await _client.GetAsync($"/api/v1/links/{created!.Codigo}/stats");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var estatisticas = await response.Content.ReadFromJsonAsync<EstatisticasLinkDTO>();
        Assert.Equal(created.Codigo, estatisticas!.Codigo);
        Assert.Equal(1, estatisticas.TotalCliques);
        Assert.Equal("Mobile", estatisticas.DistribuicaoDispositivos.Single().TipoDispositivo);
    }

    [Fact(DisplayName = "Analytics sem sessão deve retornar 401")]
    public async Task GetStats_WithoutSession_Returns401()
    {
        using var client = _factory.CreateClient();

        var response = await client.GetAsync("/api/v1/links/slug-nao-existe/stats");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact(DisplayName = "Pastas e etiquetas devem ser criadas, editadas e filtradas")]
    public async Task LinkOrganization_CreateUpdateAndFilter_Works()
    {
        string slug = $"org-{Guid.NewGuid():N}"[..16];
        var createResponse = await _client.PostAsJsonAsync("/api/v1/links", new
        {
            UrlOriginal = "https://www.organization-test.com",
            CodigoPersonalizado = slug,
            Pasta = "Campanhas",
            Etiquetas = new[] { "Social", "Lançamento" }
        });

        Assert.Equal(HttpStatusCode.Created, createResponse.StatusCode);
        var created = await createResponse.Content.ReadFromJsonAsync<LinkEncurtadoDTO>();
        Assert.Equal("Campanhas", created!.Pasta);
        Assert.Equal(["social", "lançamento"], created.Etiquetas);

        var updateResponse = await _client.PatchAsJsonAsync(
            $"/api/v1/links/{slug}/metadata",
            new { Pasta = "Arquivo", Etiquetas = new[] { "Evergreen" } });
        Assert.Equal(HttpStatusCode.OK, updateResponse.StatusCode);

        var filtered = await (await _client.GetAsync("/api/v1/links?pasta=Arquivo&etiqueta=evergreen"))
            .Content.ReadFromJsonAsync<ResultadoPaginadoDTO<LinkEncurtadoDTO>>();
        Assert.Contains(filtered!.Itens, link => link.Codigo == slug && link.Etiquetas.SequenceEqual(["evergreen"]));
    }

    [Fact(DisplayName = "GET /api/v1/links/export.csv deve exportar somente os links da sessão")]
    public async Task ExportCsv_ReturnsOwnerLinks()
    {
        string slug = $"csv-{Guid.NewGuid():N}"[..16];
        await _client.PostAsJsonAsync("/api/v1/links", new
        {
            UrlOriginal = "https://www.csv-test.com/path?q=a,b",
            CodigoPersonalizado = slug,
            Pasta = "Relatórios",
            Etiquetas = new[] { "mensal" }
        });

        var response = await _client.GetAsync("/api/v1/links/export.csv");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("text/csv", response.Content.Headers.ContentType?.MediaType);
        string csv = await response.Content.ReadAsStringAsync();
        Assert.Contains("Código,URL original,Pasta,Etiquetas", csv);
        Assert.Contains(slug, csv);
        Assert.Contains("\"https://www.csv-test.com/path?q=a,b\"", csv);
        Assert.Contains("Relatórios", csv);
    }

    [Fact(DisplayName = "Domínio personalizado válido deve redirecionar somente no host correto")]
    public async Task CustomDomain_ValidHost_Redirects()
    {
        string slug = $"domain-{Guid.NewGuid():N}"[..18];
        var response = await _client.PostAsJsonAsync("/api/v1/links", new
        {
            UrlOriginal = "https://www.custom-domain-target.com",
            CodigoPersonalizado = slug,
            DominioPersonalizado = "go.example.test"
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
            UrlOriginal = "https://www.rejected-domain.com",
            DominioPersonalizado = "https://www.youtube.com/"
        });
        Assert.Equal(HttpStatusCode.BadRequest, rejected.StatusCode);
        string error = await rejected.Content.ReadAsStringAsync();
        Assert.Contains("sem https://, barras ou caminhos", error);
    }

    [Fact(DisplayName = "Estatísticas devem comparar o período selecionado com o anterior")]
    public async Task GetStats_SelectedPeriod_ReturnsComparison()
    {
        await CriarConta(_client);

        var created = await (await _client.PostAsJsonAsync("/api/v1/links",
            new { UrlOriginal = "https://www.period-test.com" }))
            .Content.ReadFromJsonAsync<LinkEncurtadoDTO>();

        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<LinkPulseDbContext>();
            db.Cliques.AddRange(
                new Clique { Id = Guid.NewGuid(), IdLink = created!.Id, RegistradoEm = DateTimeOffset.UtcNow, TipoDispositivo = "Desktop" },
                new Clique { Id = Guid.NewGuid(), IdLink = created.Id, RegistradoEm = DateTimeOffset.UtcNow.AddDays(-8), TipoDispositivo = "Desktop" },
                new Clique { Id = Guid.NewGuid(), IdLink = created.Id, RegistradoEm = DateTimeOffset.UtcNow.AddDays(-100), TipoDispositivo = "Mobile" });
            await db.SaveChangesAsync();
        }

        var stats = await (await _client.GetAsync($"/api/v1/links/{created!.Codigo}/stats?dias=7"))
            .Content.ReadFromJsonAsync<EstatisticasLinkDTO>();

        Assert.Equal(7, stats!.DiasPeriodo);
        Assert.Equal(7, stats.CliquesPorDia.Count);
        Assert.Equal(1, stats.CliquesPeriodo);
        Assert.Equal(1, stats.CliquesPeriodoAnterior);
        Assert.Equal(0, stats.PercentualVariacao);

        var longPeriod = await (await _client.GetAsync($"/api/v1/links/{created.Codigo}/stats?dias=180"))
            .Content.ReadFromJsonAsync<EstatisticasLinkDTO>();
        Assert.Equal(180, longPeriod!.DiasPeriodo);
        Assert.Equal(3, longPeriod.CliquesPeriodo);

        var allAvailable = await (await _client.GetAsync($"/api/v1/links/{created.Codigo}/stats?dias=0"))
            .Content.ReadFromJsonAsync<EstatisticasLinkDTO>();
        Assert.True(allAvailable!.TodoHistoricoDisponivel);
        Assert.Equal(3, allAvailable.CliquesPeriodo);
        Assert.InRange(allAvailable.DiasPeriodo, 100, 102);
    }

    [Theory]
    [InlineData("toggle", HttpStatusCode.NotFound)]
    [InlineData("expiration", HttpStatusCode.Redirect)]
    [InlineData("metadata", HttpStatusCode.Redirect)]
    [InlineData("delete", HttpStatusCode.NotFound)]
    [InlineData("clear-all", HttpStatusCode.NotFound)]
    public async Task AlterarLink_InvalidaCacheEAtualizaRedirecionamento(string operacao, HttpStatusCode esperado)
    {
        using var criacao = await _client.PostAsJsonAsync("/api/v1/links", new { UrlOriginal = "https://example.com" });
        Assert.Equal(HttpStatusCode.Created, criacao.StatusCode);
        var link = (await criacao.Content.ReadFromJsonAsync<LinkEncurtadoDTO>())!;
        using var publico = _factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });
        var cache = _factory.Services.GetRequiredService<LinkCache>();

        using var primeiroAcesso = await publico.GetAsync($"/r/{link.Codigo}");
        Assert.Equal(HttpStatusCode.Redirect, primeiroAcesso.StatusCode);
        Assert.NotNull(await cache.Obter(link.Codigo));

        var expiracao = DateTimeOffset.FromUnixTimeSeconds(DateTimeOffset.UtcNow.AddHours(1).ToUnixTimeSeconds());
        using var alteracao = operacao switch
        {
            "toggle" => await _client.PatchAsync($"/api/v1/links/{link.Codigo}/toggle", null),
            "expiration" => await _client.PatchAsJsonAsync($"/api/v1/links/{link.Codigo}/expiration", new { ExpiraEm = expiracao }),
            "metadata" => await _client.PatchAsJsonAsync($"/api/v1/links/{link.Codigo}/metadata", new { Pasta = "Arquivo" }),
            "delete" => await _client.DeleteAsync($"/api/v1/links/{link.Codigo}"),
            _ => await _client.DeleteAsync("/api/v1/links/clear-all?confirmar=true")
        };
        Assert.True(alteracao.IsSuccessStatusCode);
        Assert.Null(await cache.Obter(link.Codigo));

        using var proximoAcesso = await publico.GetAsync($"/r/{link.Codigo}");
        Assert.Equal(esperado, proximoAcesso.StatusCode);
        if (operacao == "expiration")
            Assert.Equal(expiracao, (await cache.Obter(link.Codigo))!.ExpiraEm);
    }

    [Fact(DisplayName = "PATCH /api/v1/links/{slug}/toggle deve inverter IsActive")]
    public async Task ToggleLink_ChangesIsActive()
    {
        var created = await (await _client.PostAsJsonAsync("/api/v1/links",
            new { UrlOriginal = "https://www.toggle-test.com" }))
            .Content.ReadFromJsonAsync<LinkEncurtadoDTO>();

        var toggleResponse = await _client.PatchAsync($"/api/v1/links/{created!.Codigo}/toggle", null);
        Assert.Equal(HttpStatusCode.OK, toggleResponse.StatusCode);

        var toggled = await toggleResponse.Content.ReadFromJsonAsync<LinkEncurtadoDTO>();
        Assert.False(toggled!.Ativo);

        var reactivateResponse = await _client.PatchAsync($"/api/v1/links/{created.Codigo}/toggle", null);
        var reactivated = await reactivateResponse.Content.ReadFromJsonAsync<LinkEncurtadoDTO>();
        Assert.True(reactivated!.Ativo);
    }

    [Fact(DisplayName = "PATCH expiration com data futura deve retornar 200")]
    public async Task UpdateExpiration_FutureDate_Returns200()
    {
        var created = await (await _client.PostAsJsonAsync("/api/v1/links",
            new { UrlOriginal = "https://www.expiration-test.com" }))
            .Content.ReadFromJsonAsync<LinkEncurtadoDTO>();

        var futureDate = DateTimeOffset.UtcNow.AddDays(30);
        var response = await _client.PatchAsJsonAsync(
            $"/api/v1/links/{created!.Codigo}/expiration",
            new { ExpiraEm = futureDate });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var updated = await response.Content.ReadFromJsonAsync<LinkEncurtadoDTO>();
        Assert.NotNull(updated!.ExpiraEm);
        Assert.True(updated.ExpiraEm > DateTimeOffset.UtcNow);
    }

    [Fact(DisplayName = "PATCH expiration com data passada deve retornar 400")]
    public async Task UpdateExpiration_PastDate_Returns400()
    {
        var created = await (await _client.PostAsJsonAsync("/api/v1/links",
            new { UrlOriginal = "https://www.expiration-past.com" }))
            .Content.ReadFromJsonAsync<LinkEncurtadoDTO>();

        var pastDate = DateTimeOffset.UtcNow.AddDays(-1);
        var response = await _client.PatchAsJsonAsync(
            $"/api/v1/links/{created!.Codigo}/expiration",
            new { ExpiraEm = pastDate });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact(DisplayName = "DELETE /api/v1/links/{slug} deve retornar 204 e remover o link")]
    public async Task DeleteLink_ExistingSlug_Returns204()
    {
        await CriarConta(_client);

        var created = await (await _client.PostAsJsonAsync("/api/v1/links",
            new { UrlOriginal = "https://www.delete-test.com" }))
            .Content.ReadFromJsonAsync<LinkEncurtadoDTO>();

        var deleteResponse = await _client.DeleteAsync($"/api/v1/links/{created!.Codigo}");
        Assert.Equal(HttpStatusCode.NoContent, deleteResponse.StatusCode);

        var statsResponse = await _client.GetAsync($"/api/v1/links/{created.Codigo}/stats");
        Assert.Equal(HttpStatusCode.NotFound, statsResponse.StatusCode);
    }

    [Fact(DisplayName = "DELETE /api/v1/links/clear-all deve limpar o banco relacional")]
    public async Task ClearAllLinks_WithConfirmation_RemovesAllLinks()
    {
        await _client.PostAsJsonAsync("/api/v1/links", new { UrlOriginal = "https://www.clear-all-test.com" });

        var deleteResponse = await _client.DeleteAsync("/api/v1/links/clear-all?confirmar=true");
        Assert.Equal(HttpStatusCode.NoContent, deleteResponse.StatusCode);

        var list = await (await _client.GetAsync("/api/v1/links"))
            .Content.ReadFromJsonAsync<ResultadoPaginadoDTO<LinkEncurtadoDTO>>();
        Assert.NotNull(list);
        Assert.Equal(0, list!.TotalItens);
    }

    [Fact(DisplayName = "GET /r/{slug} deve redirecionar para a URL original")]
    public async Task Redirect_ExistingSlug_Redirects()
    {
        var created = await (await _client.PostAsJsonAsync("/api/v1/links",
            new { UrlOriginal = "https://www.redirect-test.com" }))
            .Content.ReadFromJsonAsync<LinkEncurtadoDTO>();

        using var noRedirectClient = _factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });

        var response = await noRedirectClient.GetAsync($"/r/{created!.Codigo}");

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.Equal("https://www.redirect-test.com/", response.Headers.Location?.ToString());
    }

    [Fact(DisplayName = "Clique redirecionado deve passar pela caixa de saída durável")]
    public async Task Redirect_ClickOutbox_IsEventuallyProcessed()
    {
        await CriarConta(_client);

        var created = await (await _client.PostAsJsonAsync("/api/v1/links",
            new { UrlOriginal = "https://www.outbox-test.com" }))
            .Content.ReadFromJsonAsync<LinkEncurtadoDTO>();
        using var noRedirectClient = _factory.CreateClient(
            new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });

        Assert.Equal(HttpStatusCode.Redirect, (await noRedirectClient.GetAsync($"/r/{created!.Codigo}")).StatusCode);

        EstatisticasLinkDTO? stats = null;
        for (int attempt = 0; attempt < 30; attempt++)
        {
            stats = await (await _client.GetAsync($"/api/v1/links/{created.Codigo}/stats"))
                .Content.ReadFromJsonAsync<EstatisticasLinkDTO>();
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
        await CriarConta(_client);

        var created = await (await _client.PostAsJsonAsync("/api/v1/links",
            new { UrlOriginal = "https://www.qr-analytics-test.com" }))
            .Content.ReadFromJsonAsync<LinkEncurtadoDTO>();
        using var noRedirectClient = _factory.CreateClient(
            new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });
        noRedirectClient.DefaultRequestHeaders.UserAgent.ParseAdd("Mozilla/5.0 Mobile");

        var response = await noRedirectClient.GetAsync($"/r/{created!.Codigo}?source=qr");
        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);

        EstatisticasLinkDTO? stats = null;
        for (int attempt = 0; attempt < 30; attempt++)
        {
            stats = await (await _client.GetAsync($"/api/v1/links/{created.Codigo}/stats"))
                .Content.ReadFromJsonAsync<EstatisticasLinkDTO>();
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
        string payload = $"{{\"urlOriginal\":\"https://example.com/{new string('a', 70_000)}\"}}";
        using var content = new StringContent(payload, Encoding.UTF8, "application/json");

        var response = await _client.PostAsync("/api/v1/links", content);

        Assert.Equal(HttpStatusCode.RequestEntityTooLarge, response.StatusCode);
    }

    [Fact(DisplayName = "Fuzzing de JSON malformado não deve causar resposta 5xx")]
    public async Task MalformedJsonFuzzing_NeverReturns5xx()
    {
        var payloads = new List<string>
        {
            string.Empty, "{", "[", "null", "[]", "{}", "{\"urlOriginal\":", "{\"urlOriginal\":null}",
            "{\"urlOriginal\":true}", "{\"urlOriginal\":[]}", "{\"urlOriginal\":\"\\uD800\"}"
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
            new { UrlOriginal = "https://www.privacy-signal-test.com" }))
            .Content.ReadFromJsonAsync<LinkEncurtadoDTO>();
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
            new { UrlOriginal = "https://www.minimized-analytics-test.com" }))
            .Content.ReadFromJsonAsync<LinkEncurtadoDTO>();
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

    private static async Task CriarSessaoVisitante(HttpClient client)
    {
        await AtualizarCabecalhoCsrf(client);
        var response = await client.PostAsync("/api/v1/auth/session", null);
        response.EnsureSuccessStatusCode();

        /* O token CSRF deve acompanhar a nova identidade da sessão. */
        await AtualizarCabecalhoCsrf(client);
    }

    private static async Task CriarConta(HttpClient client)
    {
        var response = await client.PostAsJsonAsync(
            "/api/v1/auth/register",
            new
            {
                Email = $"analytics_{Guid.NewGuid():N}@example.com",
                Senha = "analytics-password-123"
            });
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        await AtualizarCabecalhoCsrf(client);
    }

    private static async Task AtualizarCabecalhoCsrf(HttpClient client)
    {
        var response = await client.GetAsync("/api/v1/auth/csrf");
        response.EnsureSuccessStatusCode();
        var payload = await response.Content.ReadFromJsonAsync<CsrfTokenResponse>();

        client.DefaultRequestHeaders.Remove("X-CSRF-TOKEN");
        client.DefaultRequestHeaders.Add("X-CSRF-TOKEN", payload!.Token);
    }

    private sealed record CsrfTokenResponse(string Token);
    private sealed record SessionResponse(
        bool Autenticado,
        bool Visitante,
        string? Email,
        int? LimiteLinks,
        int? RetencaoAnalyticsDias);
    private sealed record RegistrationResponse(string Email, string CodigoRecuperacao);
}
