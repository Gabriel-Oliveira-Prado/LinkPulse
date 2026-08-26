using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Antiforgery;
using System.Security.Claims;

namespace LinkPulse.Server.Security;

public static class AnonymousSessionDefaults
{
    public const string AuthenticationScheme = "LinkPulse.Anonymous";
    public const string AuthorizationPolicy = "LinkOwner";
    public const string CookieName = "LinkPulse.AnonymousSession";
    public const string LegacyOwnerId = "legacy";
    public const string AccountIdClaim = "linkpulse:account_id";

    public static string GetOwnerId(ClaimsPrincipal user) =>
        user.FindFirstValue(ClaimTypes.NameIdentifier)
        ?? throw new InvalidOperationException("A sessão não possui um identificador de proprietário.");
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
