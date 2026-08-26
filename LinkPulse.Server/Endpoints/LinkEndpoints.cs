using LinkPulse.Server.Data;
using LinkPulse.Server.Models;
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

            clickQueue.TryEnqueue(new Click
            {
                Id = Guid.NewGuid(),
                LinkId = linkId,
                Timestamp = DateTimeOffset.UtcNow,
                Referrer = NormalizeHeader(httpContext.Request.Headers.Referer.ToString(), 500),
                UserAgent = NormalizeHeader(httpContext.Request.Headers.UserAgent.ToString(), 500),
                DeviceType = DeviceDetector.DetectDeviceType(httpContext.Request.Headers.UserAgent.ToString())
            });

            return Results.Redirect(originalUrl, permanent: false);
        })
        .WithName("RedirectLink")
        .WithSummary("Redireciona um slug público para sua URL original");

        return routes;
    }

    private static string? NormalizeHeader(string value, int maximumLength)
    {
        if (string.IsNullOrWhiteSpace(value))
            return null;

        return value.Length <= maximumLength ? value : value[..maximumLength];
    }
}
