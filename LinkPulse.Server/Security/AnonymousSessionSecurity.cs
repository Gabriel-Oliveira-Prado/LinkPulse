using LinkPulse.Server.Data;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Authentication;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace LinkPulse.Server.Security;

public static class AnonymousSessionDefaults
{
    public const string AuthenticationScheme = "LinkPulse.Anonymous";
    public const string AuthorizationPolicy = "LinkOwner";
    public const string CookieName = "LinkPulse.AnonymousSession";
    public const string AccountIdClaim = "linkpulse:account_id";
    public const string SecurityStampClaim = "linkpulse:security_stamp";

    public static string GetOwnerId(ClaimsPrincipal user) =>
        user.FindFirstValue(ClaimTypes.NameIdentifier)
        ?? throw new InvalidOperationException("A sessão não possui um identificador de proprietário.");

    public static Guid? GetAccountId(ClaimsPrincipal user) =>
        Guid.TryParse(user.FindFirstValue(AccountIdClaim), out Guid accountId)
            ? accountId
            : null;
}

public sealed class SessionCookieEvents(LinkPulseDbContext db) : CookieAuthenticationEvents
{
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
        string? accountIdValue = context.Principal?.FindFirstValue(AnonymousSessionDefaults.AccountIdClaim);
        if (accountIdValue is null)
            return;

        string? presentedStamp = context.Principal?.FindFirstValue(AnonymousSessionDefaults.SecurityStampClaim);
        bool validAccountId = Guid.TryParse(accountIdValue, out Guid accountId);
        string? currentStamp = validAccountId
            ? await db.Usuarios
                .AsNoTracking()
                .Where(account => account.Id == accountId)
                .Select(account => account.SeloSeguranca)
                .FirstOrDefaultAsync(context.HttpContext.RequestAborted)
            : null;

        if (currentStamp is not null &&
            string.Equals(currentStamp, presentedStamp, StringComparison.Ordinal))
        {
            return;
        }

        context.RejectPrincipal();
        await context.HttpContext.SignOutAsync(AnonymousSessionDefaults.AuthenticationScheme);
    }
}

public sealed class AntiforgeryEndpointFilter(IAntiforgery antiforgery) : IEndpointFilter
{
    public async ValueTask<object?> InvokeAsync(EndpointFilterInvocationContext context, EndpointFilterDelegate next)
    {
        if (HttpMethods.IsGet(context.HttpContext.Request.Method) ||
            HttpMethods.IsHead(context.HttpContext.Request.Method) ||
            HttpMethods.IsOptions(context.HttpContext.Request.Method))
        {
            return await next(context);
        }

        try
        {
            await antiforgery.ValidateRequestAsync(context.HttpContext);
        }
        catch (AntiforgeryValidationException)
        {
            return Results.Problem(
                statusCode: StatusCodes.Status400BadRequest,
                title: "Requisição inválida",
                detail: "O token de segurança está ausente ou expirou. Atualize a página e tente novamente.");
        }

        return await next(context);
    }
}

public static class AnonymousSessionSecurityExtensions
{
    public static IServiceCollection AddAnonymousSessionSecurity(
        this IServiceCollection services,
        IWebHostEnvironment environment)
    {
        services.AddScoped<AntiforgeryEndpointFilter>();
        services.AddScoped<SessionCookieEvents>();

        services.AddAuthentication(AnonymousSessionDefaults.AuthenticationScheme)
            .AddCookie(AnonymousSessionDefaults.AuthenticationScheme, options =>
            {
                options.Cookie.Name = AnonymousSessionDefaults.CookieName;
                options.Cookie.HttpOnly = true;
                options.Cookie.SameSite = SameSiteMode.Strict;
                options.Cookie.SecurePolicy = environment.IsDevelopment() || environment.IsEnvironment("Testing")
                    ? CookieSecurePolicy.SameAsRequest
                    : CookieSecurePolicy.Always;
                options.Cookie.Path = "/";
                options.ExpireTimeSpan = TimeSpan.FromDays(365);
                options.SlidingExpiration = true;
                options.EventsType = typeof(SessionCookieEvents);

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
            options.AddPolicy(AnonymousSessionDefaults.AuthorizationPolicy, policy =>
                policy.RequireAuthenticatedUser()
                    .RequireClaim(ClaimTypes.NameIdentifier));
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
