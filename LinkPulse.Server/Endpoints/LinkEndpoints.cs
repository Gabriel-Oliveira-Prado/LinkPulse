using LinkPulse.Server.Data;
using LinkPulse.Server.Models;
using LinkPulse.Server.Security;
using LinkPulse.Server.Services;
using Microsoft.EntityFrameworkCore;

namespace LinkPulse.Server.Endpoints;

public static class LinkEndpoints
{
    public static IEndpointRouteBuilder MapLinkEndpoints(this IEndpointRouteBuilder routes)
    {
        routes.MapGet("/r/{slug}", async Task<IResult> (
            string slug,
            LinkPulseDbContext db,
            LinkCache cache,
            ClickQueue clickQueue,
            IConfiguration configuration,
            HttpContext httpContext) =>
        {
            var cached = await cache.GetAsync(slug);

            Guid linkId;
            string originalUrl;

            if (cached is not null)
            {
                bool isExpired = cached.ExpiresAt is { } expiresAt && expiresAt <= DateTimeOffset.UtcNow;
                if (!cached.IsActive || isExpired)
                {
                    await cache.RemoveAsync(slug);
                    return Results.Content(
                        ErrorPages.LinkExpiredOrInactive(slug),
                        "text/html; charset=utf-8",
                        statusCode: StatusCodes.Status404NotFound);
                }

                linkId = cached.Id;
                originalUrl = cached.OriginalUrl;
            }
            else
            {
                var link = await db.Links
                    .AsNoTracking()
                    .FirstOrDefaultAsync(l => l.Slug == slug, httpContext.RequestAborted);

                if (link is null)
                {
                    return Results.Content(
                        ErrorPages.LinkNotFound(slug),
                        "text/html; charset=utf-8",
                        statusCode: StatusCodes.Status404NotFound);
                }

                bool isExpired = link.ExpiresAt is { } expiresAt && expiresAt <= DateTimeOffset.UtcNow;
                if (!link.IsActive || isExpired)
                {
                    return Results.Content(
                        ErrorPages.LinkExpiredOrInactive(slug),
                        "text/html; charset=utf-8",
                        statusCode: StatusCodes.Status404NotFound);
                }

                linkId = link.Id;
                originalUrl = link.OriginalUrl;
                await cache.SetAsync(slug, new CachedLinkEntry(link.Id, link.OriginalUrl, link.IsActive, link.ExpiresAt));
            }

            await RecordAnalyticsAsync(linkId, db, clickQueue, configuration, httpContext);

            return Results.Redirect(originalUrl, permanent: false);
        })
        .WithName("RedirectLink")
        .WithSummary("Redireciona um slug público para sua URL original");

        routes.MapGet("/{slug:regex(^[a-zA-Z0-9_-]+$):minlength(3):maxlength(20)}", async Task<IResult> (
            string slug,
            LinkPulseDbContext db,
            ClickQueue clickQueue,
            IConfiguration configuration,
            HttpContext httpContext) =>
        {
            string host = httpContext.Request.Host.Host.TrimEnd('.').ToLowerInvariant();
            string[] allowedDomains = configuration.GetSection("CustomDomains:Allowed").Get<string[]>() ?? [];
            bool hostIsAllowed = allowedDomains.Any(domain =>
                string.Equals(domain.Trim().TrimEnd('.'), host, StringComparison.OrdinalIgnoreCase));
            if (!hostIsAllowed)
                return Results.NotFound();

            var link = await db.Links
                .AsNoTracking()
                .FirstOrDefaultAsync(
                    item => item.Slug == slug && item.CustomDomain == host,
                    httpContext.RequestAborted);
            bool isExpired = link?.ExpiresAt is { } expiresAt && expiresAt <= DateTimeOffset.UtcNow;
            if (link is null || !link.IsActive || isExpired)
            {
                return Results.Content(
                    ErrorPages.LinkNotFound(slug),
                    "text/html; charset=utf-8",
                    statusCode: StatusCodes.Status404NotFound);
            }

            await RecordAnalyticsAsync(link.Id, db, clickQueue, configuration, httpContext);

            return Results.Redirect(link.OriginalUrl, permanent: false);
        })
        .WithName("RedirectCustomDomainLink")
        .WithSummary("Redireciona um slug no domínio personalizado autorizado");

        return routes;
    }

    private static async Task RecordAnalyticsAsync(
        Guid linkId,
        LinkPulseDbContext db,
        ClickQueue clickQueue,
        IConfiguration configuration,
        HttpContext httpContext)
    {
        if (configuration.GetValue<bool?>("Privacy:AnalyticsEnabled") is false)
            return;

        bool respectPrivacySignals =
            configuration.GetValue<bool?>("Privacy:RespectPrivacySignals") is not false;
        if (!AnalyticsPrivacy.ShouldRecordAnalytics(httpContext.Request.Headers, respectPrivacySignals))
            return;

        string userAgent = httpContext.Request.Headers.UserAgent.ToString();
        await clickQueue.EnqueueAsync(db, new PendingClick
        {
            Id = Guid.NewGuid(),
            LinkId = linkId,
            Timestamp = DateTimeOffset.UtcNow,
            Referrer = AnalyticsPrivacy.MinimizeReferrer(httpContext.Request.Headers.Referer.ToString()),
            // O valor bruto é usado apenas em memória para classificar e nunca é persistido.
            UserAgent = null,
            DeviceType = DeviceDetector.DetectDeviceType(userAgent),
            AccessSource = string.Equals(
                httpContext.Request.Query["source"].ToString(),
                "qr",
                StringComparison.OrdinalIgnoreCase)
                ? "qr"
                : "direct"
        }, httpContext.RequestAborted);
    }
}
