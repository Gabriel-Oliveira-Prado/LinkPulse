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
            FilaCliques filaCliques,
            IConfiguration configuration,
            HttpContext httpContext) =>
        {
            var cached = await cache.GetAsync(slug);

            Guid idLink;
            string urlOriginal;

            if (cached is not null)
            {
                bool expirado = cached.ExpiraEm is { } expiraEm && expiraEm <= DateTimeOffset.UtcNow;
                if (!cached.Ativo || expirado)
                {
                    await cache.RemoveAsync(slug);
                    return Results.Content(
                        ErrorPages.LinkExpiredOrInactive(slug),
                        "text/html; charset=utf-8",
                        statusCode: StatusCodes.Status404NotFound);
                }

                idLink = cached.Id;
                urlOriginal = cached.UrlOriginal;
            }
            else
            {
                var link = await db.LinksEncurtados
                    .AsNoTracking()
                    .FirstOrDefaultAsync(l => l.Codigo == slug, httpContext.RequestAborted);

                if (link is null)
                {
                    return Results.Content(
                        ErrorPages.LinkNotFound(slug),
                        "text/html; charset=utf-8",
                        statusCode: StatusCodes.Status404NotFound);
                }

                bool expirado = link.ExpiraEm is { } expiraEm && expiraEm <= DateTimeOffset.UtcNow;
                if (!link.Ativo || expirado)
                {
                    return Results.Content(
                        ErrorPages.LinkExpiredOrInactive(slug),
                        "text/html; charset=utf-8",
                        statusCode: StatusCodes.Status404NotFound);
                }

                idLink = link.Id;
                urlOriginal = link.UrlOriginal;
                await cache.SetAsync(slug, new CachedLinkEntry(link.Id, link.UrlOriginal, link.Ativo, link.ExpiraEm));
            }

            await RecordAnalyticsAsync(idLink, db, filaCliques, configuration, httpContext);

            return Results.Redirect(urlOriginal, permanent: false);
        })
        .WithName("RedirectLink")
        .WithSummary("Redireciona um slug público para sua URL original");

        routes.MapGet("/{slug:regex(^[a-zA-Z0-9_-]+$):minlength(3):maxlength(20)}", async Task<IResult> (
            string slug,
            LinkPulseDbContext db,
            FilaCliques filaCliques,
            IConfiguration configuration,
            HttpContext httpContext) =>
        {
            string host = httpContext.Request.Host.Host.TrimEnd('.').ToLowerInvariant();
            string[] allowedDomains = configuration.GetSection("CustomDomains:Allowed").Get<string[]>() ?? [];
            bool hostIsAllowed = allowedDomains.Any(domain =>
                string.Equals(domain.Trim().TrimEnd('.'), host, StringComparison.OrdinalIgnoreCase));
            if (!hostIsAllowed)
                return Results.NotFound();

            var link = await db.LinksEncurtados
                .AsNoTracking()
                .FirstOrDefaultAsync(
                    item => item.Codigo == slug && item.DominioPersonalizado == host,
                    httpContext.RequestAborted);
            bool expirado = link?.ExpiraEm is { } expiraEm && expiraEm <= DateTimeOffset.UtcNow;
            if (link is null || !link.Ativo || expirado)
            {
                return Results.Content(
                    ErrorPages.LinkNotFound(slug),
                    "text/html; charset=utf-8",
                    statusCode: StatusCodes.Status404NotFound);
            }

            await RecordAnalyticsAsync(link.Id, db, filaCliques, configuration, httpContext);

            return Results.Redirect(link.UrlOriginal, permanent: false);
        })
        .WithName("RedirectCustomDomainLink")
        .WithSummary("Redireciona um slug no domínio personalizado autorizado");

        return routes;
    }

    private static async Task RecordAnalyticsAsync(
        Guid idLink,
        LinkPulseDbContext db,
        FilaCliques filaCliques,
        IConfiguration configuration,
        HttpContext httpContext)
    {
        if (!ConfiguracaoPrivacidade.AnalyticsAtivo(configuration))
            return;

        bool respeitarSinaisPrivacidade = ConfiguracaoPrivacidade.RespeitarSinais(configuration);
        if (!PrivacidadeAnalytics.DeveRegistrar(httpContext.Request.Headers, respeitarSinaisPrivacidade))
            return;

        string userAgent = httpContext.Request.Headers.UserAgent.ToString();
        await filaCliques.EnfileirarAsync(db, new CliquePendente
        {
            Id = Guid.NewGuid(),
            IdLink = idLink,
            RegistradoEm = DateTimeOffset.UtcNow,
            Referenciador = PrivacidadeAnalytics.MinimizarReferenciador(httpContext.Request.Headers.Referer.ToString()),
            TipoDispositivo = DeviceDetector.DetectDeviceType(userAgent),
            OrigemAcesso = string.Equals(
                httpContext.Request.Query["source"].ToString(),
                "qr",
                StringComparison.OrdinalIgnoreCase)
                ? "qr"
                : "direct"
        }, httpContext.RequestAborted);
    }
}
