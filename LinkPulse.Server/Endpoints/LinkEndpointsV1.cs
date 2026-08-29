using FluentValidation;
using LinkPulse.Server.Data;
using LinkPulse.Server.Dtos;
using LinkPulse.Server.Models;
using LinkPulse.Server.Security;
using LinkPulse.Server.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using System.Security.Claims;
using System.Text;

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
            IConfiguration configuration,
            ClaimsPrincipal user,
            CancellationToken cancellationToken) =>
        {
            string ownerId = AnonymousSessionDefaults.GetOwnerId(user);
            var validationResult = await validator.ValidateAsync(request, cancellationToken);
            if (!validationResult.IsValid)
                return Results.ValidationProblem(validationResult.ToDictionary());

            if (!TryNormalizeAllowedCustomDomain(request.CustomDomain, configuration, out string? customDomain))
                return CustomDomainNotAllowed(request.CustomDomain);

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
                    CustomDomain = customDomain,
                    Folder = NormalizeFolder(request.Folder),
                    Tags = SerializeTags(request.Tags),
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
            string? search = null,
            string? folder = null,
            string? tag = null,
            string? status = null,
            DateOnly? createdOn = null,
            CancellationToken cancellationToken = default) =>
        {
            page = Math.Max(1, page);
            pageSize = Math.Clamp(pageSize, 1, 50);

            string ownerId = AnonymousSessionDefaults.GetOwnerId(user);
            var query = db.Links.AsNoTracking().Where(link => link.OwnerId == ownerId);
            if (!string.IsNullOrWhiteSpace(search))
            {
                string pattern = $"%{search.Trim()}%";
                query = query.Where(link =>
                    EF.Functions.Like(link.Slug, pattern) ||
                    EF.Functions.Like(link.OriginalUrl, pattern));
            }
            if (!string.IsNullOrWhiteSpace(folder))
                query = query.Where(link => link.Folder == folder.Trim());
            if (!string.IsNullOrWhiteSpace(tag))
            {
                string tagToken = $"|{NormalizeTag(tag)}|";
                query = query.Where(link => link.Tags.Contains(tagToken));
            }

            var now = DateTimeOffset.UtcNow;
            query = status?.ToLowerInvariant() switch
            {
                "active" => query.Where(link => link.IsActive && (link.ExpiresAt == null || link.ExpiresAt > now)),
                "inactive" => query.Where(link => !link.IsActive),
                "expired" => query.Where(link => link.ExpiresAt != null && link.ExpiresAt <= now),
                _ => query
            };
            if (createdOn is { } createdDate)
            {
                var start = new DateTimeOffset(createdDate.ToDateTime(TimeOnly.MinValue), TimeSpan.Zero);
                var end = start.AddDays(1);
                query = query.Where(link => link.CreatedAt >= start && link.CreatedAt < end);
            }
            int totalCount = await query.CountAsync(cancellationToken);
            int totalPages = (int)Math.Ceiling(totalCount / (double)pageSize);
            long offset = ((long)page - 1) * pageSize;

            var pageItems = offset > int.MaxValue
                ? []
                : await query
                    .OrderByDescending(l => l.CreatedAt)
                    .Skip((int)offset)
                    .Take(pageSize)
                    .Select(l => new
                    {
                        l.Id,
                        l.Slug,
                        l.OriginalUrl,
                        l.CreatedAt,
                        l.ExpiresAt,
                        l.IsActive,
                        TotalClicks = l.Clicks.Count(),
                        l.Folder,
                        l.Tags,
                        l.CustomDomain
                    })
                    .ToListAsync(cancellationToken);

            List<LinkDto> items = pageItems
                .Select(link => new LinkDto(
                    link.Id,
                    link.Slug,
                    link.OriginalUrl,
                    link.CreatedAt,
                    link.ExpiresAt,
                    link.IsActive,
                    link.TotalClicks,
                    link.Folder,
                    DeserializeTags(link.Tags),
                    link.CustomDomain))
                .ToList();

            return Results.Ok(new PagedResult<LinkDto>(items, totalCount, page, pageSize, totalPages));
        })
        .RequireRateLimiting("ApiManagementPolicy")
        .WithName("v1_GetLinks")
        .WithSummary("Lista links com paginação");

        group.MapGet("/links/export.csv", async Task<IResult> (
            LinkPulseDbContext db,
            ClaimsPrincipal user,
            CancellationToken cancellationToken) =>
        {
            string ownerId = AnonymousSessionDefaults.GetOwnerId(user);
            var links = await db.Links
                .AsNoTracking()
                .Where(link => link.OwnerId == ownerId)
                .OrderByDescending(link => link.CreatedAt)
                .Select(link => new
                {
                    link.Slug,
                    link.OriginalUrl,
                    link.Folder,
                    link.Tags,
                    link.CustomDomain,
                    link.CreatedAt,
                    link.ExpiresAt,
                    link.IsActive,
                    TotalClicks = link.Clicks.Count()
                })
                .ToListAsync(cancellationToken);

            var csv = new StringBuilder("Slug,URL Original,Pasta,Etiquetas,Domínio personalizado,Criado em,Expira em,Ativo,Cliques\r\n");
            foreach (var link in links)
            {
                csv.AppendJoin(',',
                    EscapeCsv(link.Slug),
                    EscapeCsv(link.OriginalUrl),
                    EscapeCsv(link.Folder ?? string.Empty),
                    EscapeCsv(string.Join(';', DeserializeTags(link.Tags))),
                    EscapeCsv(link.CustomDomain ?? string.Empty),
                    EscapeCsv(link.CreatedAt.ToString("O")),
                    EscapeCsv(link.ExpiresAt?.ToString("O") ?? string.Empty),
                    link.IsActive ? "true" : "false",
                    link.TotalClicks.ToString());
                csv.Append("\r\n");
            }

            byte[] content = [.. Encoding.UTF8.GetPreamble(), .. Encoding.UTF8.GetBytes(csv.ToString())];
            return Results.File(
                content,
                "text/csv; charset=utf-8",
                $"linkpulse-{DateTime.UtcNow:yyyy-MM-dd}.csv");
        })
        .RequireRateLimiting("ApiManagementPolicy")
        .WithName("v1_ExportLinks")
        .WithSummary("Exporta todos os links do proprietário em CSV");

        group.MapGet("/links/{slug}/stats", async Task<IResult> (
            string slug,
            LinkPulseDbContext db,
            ClaimsPrincipal user,
            IConfiguration configuration,
            int days = 30,
            CancellationToken cancellationToken = default) =>
        {
            days = days is 0 or 7 or 30 or 90 or 180 ? days : 30;
            bool allAvailableHistory = days == 0;
            int analyticsRetentionDays = Math.Clamp(
                configuration.GetValue<int?>("Privacy:AnalyticsRetentionDays") ?? 180,
                1,
                3650);
            string ownerId = AnonymousSessionDefaults.GetOwnerId(user);
            bool analyticsRetentionUnlimited = await db.Accounts
                .AsNoTracking()
                .AnyAsync(account => account.OwnerId == ownerId, cancellationToken);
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
                    l.IsActive,
                    l.Folder,
                    l.Tags,
                    l.CustomDomain
                })
                .FirstOrDefaultAsync(cancellationToken);

            if (link is null)
                return Results.NotFound();

            var clickQuery = db.Clicks.AsNoTracking().Where(c => c.LinkId == link.Id);
            int totalClicks = await clickQuery.CountAsync(cancellationToken);

            var today = new DateTimeOffset(DateTime.UtcNow.Date, TimeSpan.Zero);
            var tomorrow = today.AddDays(1);
            DateTimeOffset? oldestClick = await clickQuery
                .OrderBy(click => click.Timestamp)
                .Select(click => (DateTimeOffset?)click.Timestamp)
                .FirstOrDefaultAsync(cancellationToken);
            var availableFrom = oldestClick is { } oldest
                ? new DateTimeOffset(oldest.UtcDateTime.Date, TimeSpan.Zero)
                : today;
            if (!analyticsRetentionUnlimited)
            {
                var guestRetentionStart = today.AddDays(-(analyticsRetentionDays - 1));
                if (availableFrom < guestRetentionStart)
                    availableFrom = guestRetentionStart;
            }
            int periodDays = allAvailableHistory
                ? Math.Max(1, (today - availableFrom).Days + 1)
                : days;
            var currentPeriodStart = allAvailableHistory
                ? availableFrom
                : today.AddDays(-(periodDays - 1));
            var previousPeriodStart = currentPeriodStart.AddDays(-periodDays);
            var queryStart = allAvailableHistory ? currentPeriodStart : previousPeriodStart;
            var recentTimestamps = await clickQuery
                .Where(c => c.Timestamp >= queryStart && c.Timestamp < tomorrow)
                .Select(c => c.Timestamp)
                .ToListAsync(cancellationToken);

            var currentTimestamps = recentTimestamps
                .Where(timestamp => timestamp >= currentPeriodStart)
                .ToList();
            int periodClicks = currentTimestamps.Count;
            int previousPeriodClicks = allAvailableHistory ? 0 : recentTimestamps.Count - periodClicks;
            double? changePercentage = allAvailableHistory
                ? null
                : previousPeriodClicks == 0
                    ? periodClicks == 0 ? 0 : null
                    : Math.Round((periodClicks - previousPeriodClicks) * 100d / previousPeriodClicks, 1);

            var countsByDay = currentTimestamps
                .GroupBy(timestamp => timestamp.UtcDateTime.ToString("yyyy-MM-dd"))
                .ToDictionary(grouping => grouping.Key, grouping => grouping.Count());

            var clicksByDay = Enumerable.Range(0, periodDays)
                .Select(day => today.AddDays(-(periodDays - 1) + day).ToString("yyyy-MM-dd"))
                .Select(date => new ClickByDayDto(date, countsByDay.GetValueOrDefault(date)))
                .ToList();

            var periodQuery = clickQuery
                .Where(c => c.Timestamp >= currentPeriodStart && c.Timestamp < tomorrow);

            var topReferrers = await periodQuery
                .GroupBy(c => c.Referrer ?? "Direto / Desconhecido")
                .OrderByDescending(grouping => grouping.Count())
                .Take(5)
                .Select(grouping => new ReferrerDto(grouping.Key, grouping.Count()))
                .ToListAsync(cancellationToken);

            var deviceBreakdown = await periodQuery
                .GroupBy(c => c.DeviceType ?? "Desconhecido")
                .OrderByDescending(grouping => grouping.Count())
                .Select(grouping => new DeviceBreakdownDto(grouping.Key, grouping.Count()))
                .ToListAsync(cancellationToken);

            var accessSourceBreakdown = await periodQuery
                .GroupBy(c => c.AccessSource == "qr" ? "qr" : "direct")
                .OrderByDescending(grouping => grouping.Count())
                .Select(grouping => new AccessSourceBreakdownDto(grouping.Key, grouping.Count()))
                .ToListAsync(cancellationToken);

            var qrDeviceBreakdown = await periodQuery
                .Where(c => c.AccessSource == "qr")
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
                periodDays,
                allAvailableHistory,
                availableFrom,
                analyticsRetentionDays,
                analyticsRetentionUnlimited,
                periodClicks,
                previousPeriodClicks,
                changePercentage,
                link.Folder,
                DeserializeTags(link.Tags),
                link.CustomDomain,
                clicksByDay,
                topReferrers,
                deviceBreakdown,
                accessSourceBreakdown,
                qrDeviceBreakdown));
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

        group.MapPatch("/links/{slug}/metadata", async Task<IResult> (
            string slug,
            UpdateLinkMetadataRequest request,
            IValidator<UpdateLinkMetadataRequest> validator,
            LinkPulseDbContext db,
            IConfiguration configuration,
            LinkCache cache,
            ClaimsPrincipal user,
            CancellationToken cancellationToken) =>
        {
            var validation = await validator.ValidateAsync(request, cancellationToken);
            if (!validation.IsValid)
                return Results.ValidationProblem(validation.ToDictionary());

            if (!TryNormalizeAllowedCustomDomain(request.CustomDomain, configuration, out string? customDomain))
                return CustomDomainNotAllowed(request.CustomDomain);

            string ownerId = AnonymousSessionDefaults.GetOwnerId(user);
            var link = await db.Links.FirstOrDefaultAsync(
                item => item.Slug == slug && item.OwnerId == ownerId,
                cancellationToken);
            if (link is null)
                return Results.NotFound();

            link.Folder = NormalizeFolder(request.Folder);
            link.Tags = SerializeTags(request.Tags);
            link.CustomDomain = customDomain;
            await db.SaveChangesAsync(cancellationToken);
            await cache.RemoveAsync(slug);
            int totalClicks = await db.Clicks.CountAsync(click => click.LinkId == link.Id, cancellationToken);
            return Results.Ok(ToDto(link, totalClicks));
        })
        .RequireRateLimiting("ApiManagementPolicy")
        .WithName("v1_UpdateLinkMetadata")
        .WithSummary("Atualiza pasta e tags do link");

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
        totalClicks,
        link.Folder,
        DeserializeTags(link.Tags),
        link.CustomDomain);

    private static string? NormalizeFolder(string? folder) =>
        string.IsNullOrWhiteSpace(folder) ? null : folder.Trim();

    private static string NormalizeTag(string tag) =>
        tag.Trim().Normalize().ToLowerInvariant();

    private static string SerializeTags(IReadOnlyList<string>? tags)
    {
        if (tags is null || tags.Count == 0)
            return string.Empty;

        var normalized = tags
            .Where(tag => !string.IsNullOrWhiteSpace(tag))
            .Select(NormalizeTag)
            .Distinct(StringComparer.Ordinal)
            .ToList();
        return normalized.Count == 0 ? string.Empty : $"|{string.Join('|', normalized)}|";
    }

    private static IReadOnlyList<string> DeserializeTags(string serialized) =>
        string.IsNullOrEmpty(serialized)
            ? []
            : serialized.Split('|', StringSplitOptions.RemoveEmptyEntries);

    private static bool TryNormalizeAllowedCustomDomain(
        string? requestedDomain,
        IConfiguration configuration,
        out string? normalizedDomain)
    {
        normalizedDomain = null;
        if (string.IsNullOrWhiteSpace(requestedDomain))
            return true;

        string candidate = requestedDomain.Trim().TrimEnd('.').ToLowerInvariant();
        if (Uri.CheckHostName(candidate) != UriHostNameType.Dns)
            return false;

        string[] allowedDomains = configuration
            .GetSection("CustomDomains:Allowed")
            .Get<string[]>() ?? [];
        if (!allowedDomains.Any(domain =>
            string.Equals(domain.Trim().TrimEnd('.'), candidate, StringComparison.OrdinalIgnoreCase)))
        {
            return false;
        }

        normalizedDomain = candidate;
        return true;
    }

    private static IResult CustomDomainNotAllowed(string? domain) => Results.Problem(
        statusCode: StatusCodes.Status400BadRequest,
        title: "Domínio personalizado não autorizado",
        detail: $"O domínio '{domain}' precisa estar em CustomDomains:Allowed no servidor após a configuração de DNS/TLS.");

    private static string EscapeCsv(string value) =>
        $"\"{value.Replace("\"", "\"\"", StringComparison.Ordinal)}\"";

    private static IResult SlugConflict(string slug) => Results.Conflict(new ProblemDetails
    {
        Status = StatusCodes.Status409Conflict,
        Title = "Slug em uso",
        Detail = $"O slug customizado '{slug}' já está sendo utilizado."
    });

    private static bool IsUniqueConstraintViolation(DbUpdateException exception) =>
        exception.InnerException is SqliteException { SqliteErrorCode: 19 }
        or PostgresException { SqlState: PostgresErrorCodes.UniqueViolation };
}
