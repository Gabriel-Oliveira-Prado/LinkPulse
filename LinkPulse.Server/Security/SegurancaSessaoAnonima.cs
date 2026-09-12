using LinkPulse.Server.Interfaces;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using System.Security.Claims;

namespace LinkPulse.Server.Security;

public static class DefinicoesSessaoAnonima
{
    public const string EsquemaAutenticacao = "LinkPulse.Anonymous";
    public const string PoliticaAutorizacao = "LinkOwner";
    public const string PoliticaAutorizacaoConta = "LinkAccount";
    public const string NomeCookie = "LinkPulse.AnonymousSession";
    public const string TipoClaimIdConta = "linkpulse:account_id";
    public const string TipoClaimSeloSeguranca = "linkpulse:security_stamp";

    public static string ObterIdProprietario(ClaimsPrincipal usuario) =>
        usuario.FindFirstValue(ClaimTypes.NameIdentifier)
        ?? throw new InvalidOperationException("A sessão não possui um identificador de proprietário.");

    public static Guid? ObterIdConta(ClaimsPrincipal usuario) =>
        Guid.TryParse(usuario.FindFirstValue(TipoClaimIdConta), out Guid idConta)
            ? idConta
            : null;
}

public sealed class EventosCookieSessao : CookieAuthenticationEvents
{
    private readonly IUsuario _UsuarioRepositorio;

    public EventosCookieSessao(IUsuario usuarioRepositorio)
    {
        _UsuarioRepositorio = usuarioRepositorio;
    }

    public override Task RedirectToLogin(RedirectContext<CookieAuthenticationOptions> context)
    {
        context.Response.StatusCode = StatusCodes.Status401Unauthorized;
        return Task.CompletedTask;
    }

    public override Task RedirectToAccessDenied(RedirectContext<CookieAuthenticationOptions> context)
    {
        context.Response.StatusCode = StatusCodes.Status403Forbidden;
        return Task.CompletedTask;
    }

    public override async Task ValidatePrincipal(CookieValidatePrincipalContext context)
    {
        string? valorIdConta = context.Principal?.FindFirstValue(DefinicoesSessaoAnonima.TipoClaimIdConta);
        if (valorIdConta is null)
            return;

        string? seloApresentado = context.Principal?.FindFirstValue(DefinicoesSessaoAnonima.TipoClaimSeloSeguranca);
        bool idContaValido = Guid.TryParse(valorIdConta, out Guid idConta);
        string? seloAtual = idContaValido
            ? await _UsuarioRepositorio.ConsultarSelo(
                idConta,
                context.HttpContext.RequestAborted)
            : null;

        if (seloAtual is not null &&
            string.Equals(seloAtual, seloApresentado, StringComparison.Ordinal))
        {
            return;
        }

        context.RejectPrincipal();
        await context.HttpContext.SignOutAsync(DefinicoesSessaoAnonima.EsquemaAutenticacao);
    }
}

public sealed class FiltroAntifalsificacao(IAntiforgery antiforgery)
    : IEndpointFilter, IAsyncAuthorizationFilter
{
    public async ValueTask<object?> InvokeAsync(EndpointFilterInvocationContext context, EndpointFilterDelegate next)
    {
        if (!RequerValidacao(context.HttpContext.Request.Method) ||
            await TokenValido(context.HttpContext))
            return await next(context);

        return Results.Problem(
            statusCode: StatusCodes.Status400BadRequest,
            title: "Requisição inválida",
            detail: MensagemTokenInvalido);
    }

    public async Task OnAuthorizationAsync(AuthorizationFilterContext context)
    {
        if (!RequerValidacao(context.HttpContext.Request.Method) ||
            await TokenValido(context.HttpContext))
            return;

        context.Result = new BadRequestObjectResult(new ProblemDetails
        {
            Status = StatusCodes.Status400BadRequest,
            Title = "Requisição inválida",
            Detail = MensagemTokenInvalido
        });
    }

    private const string MensagemTokenInvalido =
        "O token de segurança está ausente ou expirou. Atualize a página e tente novamente.";

    private static bool RequerValidacao(string metodo) =>
        !HttpMethods.IsGet(metodo) &&
        !HttpMethods.IsHead(metodo) &&
        !HttpMethods.IsOptions(metodo);

    private async Task<bool> TokenValido(HttpContext contexto)
    {
        try
        {
            await antiforgery.ValidateRequestAsync(contexto);
            return true;
        }
        catch (AntiforgeryValidationException)
        {
            return false;
        }
    }
}

public static class ConfiguracaoSegurancaSessaoAnonima
{
    public static IServiceCollection AdicionarSegurancaSessaoAnonima(
        this IServiceCollection services,
        IWebHostEnvironment environment)
    {
        services.AddScoped<FiltroAntifalsificacao>();
        services.AddScoped<EventosCookieSessao>();

        services.AddAuthentication(DefinicoesSessaoAnonima.EsquemaAutenticacao)
            .AddCookie(DefinicoesSessaoAnonima.EsquemaAutenticacao, options =>
            {
                options.Cookie.Name = DefinicoesSessaoAnonima.NomeCookie;
                options.Cookie.HttpOnly = true;
                options.Cookie.SameSite = SameSiteMode.Strict;
                options.Cookie.SecurePolicy = environment.IsDevelopment() || environment.IsEnvironment("Testing")
                    ? CookieSecurePolicy.SameAsRequest
                    : CookieSecurePolicy.Always;
                options.Cookie.Path = "/";
                options.ExpireTimeSpan = TimeSpan.FromDays(365);
                options.SlidingExpiration = true;
                options.EventsType = typeof(EventosCookieSessao);

                options.Events.OnRedirectToLogin = context =>
                {
                    context.Response.StatusCode = StatusCodes.Status401Unauthorized;
                    return Task.CompletedTask;
                };
                options.Events.OnRedirectToAccessDenied = context =>
                {
                    context.Response.StatusCode = StatusCodes.Status403Forbidden;
                    return Task.CompletedTask;
                };
            });

        services.AddAuthorization(options =>
        {
            options.AddPolicy(DefinicoesSessaoAnonima.PoliticaAutorizacao, policy =>
                policy.RequireAuthenticatedUser()
                    .RequireClaim(ClaimTypes.NameIdentifier));
            options.AddPolicy(DefinicoesSessaoAnonima.PoliticaAutorizacaoConta, policy =>
                policy.RequireAuthenticatedUser()
                    .RequireClaim(ClaimTypes.NameIdentifier)
                    .RequireClaim(DefinicoesSessaoAnonima.TipoClaimIdConta));
        });

        services.AddAntiforgery(options =>
        {
            options.HeaderName = "X-CSRF-TOKEN";
            options.Cookie.Name = "LinkPulse.Antiforgery";
            options.Cookie.HttpOnly = true;
            options.Cookie.SameSite = SameSiteMode.Strict;
            options.Cookie.SecurePolicy = environment.IsDevelopment() || environment.IsEnvironment("Testing")
                ? CookieSecurePolicy.SameAsRequest
                : CookieSecurePolicy.Always;
        });

        return services;
    }
}
