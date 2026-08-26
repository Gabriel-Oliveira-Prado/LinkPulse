using FluentValidation;
using LinkPulse.Server.Data;
using LinkPulse.Server.Dtos;
using LinkPulse.Server.Models;
using LinkPulse.Server.Security;
using LinkPulse.Server.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace LinkPulse.Server.Endpoints;

public static class LinkEndpointsV1
{
    public static IEndpointRouteBuilder MapLinkEndpointsV1(this IEndpointRouteBuilder routes)
    {
        var group = routes.MapGroup("/api/v1")
            .WithTags("Links v1")
            .AddEndpointFilter<AntiforgeryEndpointFilter>()
            .RequireAuthorization(AnonymousSessionDefaults.AuthorizationPolicy);

        group.MapPost("/links", async Task<IResult> (
            CreateLinkRequest request,
            IValidator<CreateLinkRequest> validator,
            LinkPulseDbContext db,
            ClaimsPrincipal user,
            CancellationToken cancellationToken) =>
        {
            string ownerId = AnonymousSessionDefaults.GetOwnerId(user);
            var validationResult = await validator.ValidateAsync(request, cancellationToken);
            if (!validationResult.IsValid)
                return Results.ValidationProblem(validationResult.ToDictionary());

            string normalizedUrl = UrlSecurityValidator.NormalizeUrl(request.OriginalUrl);
            string? customSlug = request.CustomSlug?.Trim();

            if (customSlug is not null && await db.Links.AnyAsync(l => l.Slug == customSlug, cancellationToken))
                return SlugConflict(customSlug);

            const int maximumAttempts = 10;
            int attempts = customSlug is null ? maximumAttempts : 1;

            for (int attempt = 0; attempt < attempts; attempt++)
            {
                string slug = customSlug ?? SlugGenerator.Generate(7);
                var link = new Link
                {
                    Id = Guid.NewGuid(),
                    OwnerId = ownerId,
                    Slug = slug,
                    OriginalUrl = normalizedUrl,
                    CreatedAt = DateTimeOffset.UtcNow,
                    ExpiresAt = request.ExpiresAt,
                    IsActive = true
                };

                db.Links.Add(link);
                try
                {
                    await db.SaveChangesAsync(cancellationToken);
                    return Results.Created(
                        $"/api/v1/links/{link.Slug}/stats",
                        ToDto(link, totalClicks: 0));
                }
                catch (DbUpdateException exception) when (IsUniqueConstraintViolation(exception))
                {
                    db.Entry(link).State = EntityState.Detached;
                    if (customSlug is not null)
                        return SlugConflict(customSlug);
                }
            }

            return Results.Problem(
                statusCode: StatusCodes.Status503ServiceUnavailable,
                title: "Não foi possível gerar um slug único",
                detail: "Tente criar o link novamente.");
        })
        .RequireRateLimiting("LinkCreationPolicy")
        .WithName("v1_CreateLink")
        .WithSummary("Cria um link curto");

        group.MapGet("/links", async Task<IResult> (
            LinkPulseDbContext db,
            ClaimsPrincipal user,
            int page = 1,
            int pageSize = 10,
            CancellationToken cancellationToken = default) =>
        {
            page = Math.Max(1, page);
            pageSize = Math.Clamp(pageSize, 1, 50);

            string ownerId = AnonymousSessionDefaults.GetOwnerId(user);
            var query = db.Links.AsNoTracking().Where(link => link.OwnerId == ownerId);
            int totalCount = await query.CountAsync(cancellationToken);
            int totalPages = (int)Math.Ceiling(totalCount / (double)pageSize);
            long offset = ((long)page - 1) * pageSize;

            List<LinkDto> items = offset > int.MaxValue
                ? []
                : await query
                    .OrderByDescending(l => l.CreatedAt)
                    .Skip((int)offset)
                    .Take(pageSize)
                    .Select(l => new LinkDto(
                        l.Id,
                        l.Slug,
                        l.OriginalUrl,
                        l.CreatedAt,
                        l.ExpiresAt,
                        l.IsActive,
                        l.Clicks.Count()))
                    .ToListAsync(cancellationToken);

            return Results.Ok(new PagedResult<LinkDto>(items, totalCount, page, pageSize, totalPages));
        })
        .RequireRateLimiting("ApiManagementPolicy")
        .WithName("v1_GetLinks")
        .WithSummary("Lista links com paginação");

        group.MapGet("/links/{slug}/stats", async Task<IResult> (
            string slug,
            LinkPulseDbContext db,
            ClaimsPrincipal user,
            CancellationToken cancellationToken) =>
        {
            string ownerId = AnonymousSessionDefaults.GetOwnerId(user);
            var link = await db.Links
                .AsNoTracking()
                .Where(l => l.Slug == slug && l.OwnerId == ownerId)
                .Select(l => new
                {
                    l.Id,
                    l.Slug,
                    l.OriginalUrl,
                    l.CreatedAt,
                    l.ExpiresAt,
                    l.IsActive
                })
                .FirstOrDefaultAsync(cancellationToken);

            if (link is null)
                return Results.NotFound();

            var clickQuery = db.Clicks.AsNoTracking().Where(c => c.LinkId == link.Id);
            int totalClicks = await clickQuery.CountAsync(cancellationToken);

            var today = new DateTimeOffset(DateTime.UtcNow.Date, TimeSpan.Zero);
            var thirtyDaysAgo = today.AddDays(-29);
            var recentTimestamps = await clickQuery
                .Where(c => c.Timestamp >= thirtyDaysAgo)
                .Select(c => c.Timestamp)
                .ToListAsync(cancellationToken);

            var countsByDay = recentTimestamps
                .GroupBy(timestamp => timestamp.UtcDateTime.ToString("yyyy-MM-dd"))
                .ToDictionary(grouping => grouping.Key, grouping => grouping.Count());

            var clicksByDay = Enumerable.Range(0, 30)
                .Select(day => today.AddDays(-29 + day).ToString("yyyy-MM-dd"))
                .Select(date => new ClickByDayDto(date, countsByDay.GetValueOrDefault(date)))
                .ToList();

            var topReferrers = await clickQuery
                .GroupBy(c => c.Referrer ?? "Direto / Desconhecido")
                .OrderByDescending(grouping => grouping.Count())
                .Take(5)
                .Select(grouping => new ReferrerDto(grouping.Key, grouping.Count()))
                .ToListAsync(cancellationToken);

            var deviceBreakdown = await clickQuery
                .GroupBy(c => c.DeviceType ?? "Desconhecido")
                .OrderByDescending(grouping => grouping.Count())
                .Select(grouping => new DeviceBreakdownDto(grouping.Key, grouping.Count()))
                .ToListAsync(cancellationToken);

            return Results.Ok(new LinkStatsDto(
                link.Slug,
                link.OriginalUrl,
                link.CreatedAt,
                link.ExpiresAt,
                link.IsActive,
                totalClicks,
                clicksByDay,
                topReferrers,
                deviceBreakdown));
        })
        .RequireRateLimiting("ApiManagementPolicy")
        .WithName("v1_GetLinkStats")
        .WithSummary("Retorna as analíticas do link");

        group.MapPatch("/links/{slug}/toggle", async Task<IResult> (
            string slug,
            LinkPulseDbContext db,
            LinkCache cache,
            ClaimsPrincipal user,
            CancellationToken cancellationToken) =>
        {
            string ownerId = AnonymousSessionDefaults.GetOwnerId(user);
            var link = await db.Links.FirstOrDefaultAsync(
                l => l.Slug == slug && l.OwnerId == ownerId,
                cancellationToken);
            if (link is null)
                return Results.NotFound();

            link.IsActive = !link.IsActive;
            await db.SaveChangesAsync(cancellationToken);
            await cache.RemoveAsync(slug);

            int totalClicks = await db.Clicks.CountAsync(c => c.LinkId == link.Id, cancellationToken);
            return Results.Ok(ToDto(link, totalClicks));
        })
        .RequireRateLimiting("ApiManagementPolicy")
        .WithName("v1_ToggleLinkActive")
        .WithSummary("Ativa ou desativa um link");

        group.MapPatch("/links/{slug}/expiration", async Task<IResult> (
            string slug,
            UpdateExpirationRequest request,
            LinkPulseDbContext db,
            LinkCache cache,
            ClaimsPrincipal user,
            CancellationToken cancellationToken) =>
        {
            string ownerId = AnonymousSessionDefaults.GetOwnerId(user);
            var link = await db.Links.FirstOrDefaultAsync(
                l => l.Slug == slug && l.OwnerId == ownerId,
                cancellationToken);
            if (link is null)
                return Results.NotFound();

            if (request.ExpiresAt is { } expiresAt && expiresAt <= DateTimeOffset.UtcNow)
            {
                return Results.Problem(
                    statusCode: StatusCodes.Status400BadRequest,
                    title: "Data de expiração inválida",
                    detail: "A nova data de expiração deve ser no futuro.");
            }

            link.ExpiresAt = request.ExpiresAt;
            link.IsActive = true;
            await db.SaveChangesAsync(cancellationToken);
            await cache.RemoveAsync(slug);

            int totalClicks = await db.Clicks.CountAsync(c => c.LinkId == link.Id, cancellationToken);
            return Results.Ok(ToDto(link, totalClicks));
        })
        .RequireRateLimiting("ApiManagementPolicy")
        .WithName("v1_UpdateLinkExpiration")
        .WithSummary("Atualiza a data de expiração");

        group.MapDelete("/links/{slug}", async Task<IResult> (
            string slug,
            LinkPulseDbContext db,
            LinkCache cache,
            ClaimsPrincipal user,
            CancellationToken cancellationToken) =>
        {
            string ownerId = AnonymousSessionDefaults.GetOwnerId(user);
            var link = await db.Links.FirstOrDefaultAsync(
                l => l.Slug == slug && l.OwnerId == ownerId,
                cancellationToken);
            if (link is null)
                return Results.NotFound();

            db.Links.Remove(link);
            await db.SaveChangesAsync(cancellationToken);
            await cache.RemoveAsync(slug);

            return Results.NoContent();
        })
        .RequireRateLimiting("ApiManagementPolicy")
        .WithName("v1_DeleteLink")
        .WithSummary("Exclui um link");

        group.MapDelete("/links/clear-all", async Task<IResult> (
            [FromQuery] bool? confirm,
            LinkPulseDbContext db,
            LinkCache cache,
            ClaimsPrincipal user,
            CancellationToken cancellationToken) =>
        {
            if (confirm != true)
            {
                return Results.Problem(
                    statusCode: StatusCodes.Status400BadRequest,
                    title: "Confirmação necessária",
                    detail: "Inclua '?confirm=true' para confirmar a exclusão de todos os links.");
            }

            string ownerId = AnonymousSessionDefaults.GetOwnerId(user);

            if (db.Database.IsRelational())
            {
                await db.Clicks
                    .Where(click => click.Link.OwnerId == ownerId)
                    .ExecuteDeleteAsync(cancellationToken);
                await db.Links
                    .Where(link => link.OwnerId == ownerId)
                    .ExecuteDeleteAsync(cancellationToken);
            }
            else
            {
                var ownedLinks = await db.Links
                    .Where(link => link.OwnerId == ownerId)
                    .ToListAsync(cancellationToken);
                var ownedLinkIds = ownedLinks.Select(link => link.Id).ToList();
                var ownedClicks = await db.Clicks
                    .Where(click => ownedLinkIds.Contains(click.LinkId))
                    .ToListAsync(cancellationToken);
                db.Clicks.RemoveRange(ownedClicks);
                db.Links.RemoveRange(ownedLinks);
                await db.SaveChangesAsync(cancellationToken);
            }

            await cache.ClearAsync();
            return Results.NoContent();
        })
        .RequireRateLimiting("ApiManagementPolicy")
        .WithName("v1_ClearAllLinks")
        .WithSummary("Remove todos os links");

        return routes;
    }

    private static LinkDto ToDto(Link link, int totalClicks) => new(
        link.Id,
        link.Slug,
        link.OriginalUrl,
        link.CreatedAt,
        link.ExpiresAt,
        link.IsActive,
        totalClicks);

    private static IResult SlugConflict(string slug) => Results.Conflict(new ProblemDetails
    {
        Status = StatusCodes.Status409Conflict,
        Title = "Slug em uso",
        Detail = $"O slug customizado '{slug}' já está sendo utilizado."
    });

    private static bool IsUniqueConstraintViolation(DbUpdateException exception) =>
        exception.InnerException is SqliteException { SqliteErrorCode: 19 };
}
