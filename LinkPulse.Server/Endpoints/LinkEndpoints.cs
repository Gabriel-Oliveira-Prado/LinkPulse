using FluentValidation;
using LinkPulse.Server.Data;
using LinkPulse.Server.Dtos;
using LinkPulse.Server.Models;
using LinkPulse.Server.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using StackExchange.Redis;
using System.Text.Json;

namespace LinkPulse.Server.Endpoints;

public static class LinkEndpoints
{
    public record CachedLink(Guid Id, string OriginalUrl, bool IsActive, DateTimeOffset? ExpiresAt);

    public static IEndpointRouteBuilder MapLinkEndpoints(this IEndpointRouteBuilder routes)
    {
        var group = routes.MapGroup("");

        // Redirecionamento 302 com Cache-aside no Redis e registro assíncrono de cliques
        group.MapGet("/r/{slug}", async Task<IResult> (
            string slug,
            LinkPulseDbContext db,
            ClickQueue clickQueue,
            HttpContext httpContext,
            [FromServices] IConnectionMultiplexer? redis) =>
        {
            CachedLink? cached = null;
            string cacheKey = $"slug:{slug}";

            if (redis != null)
            {
                try
                {
                    var redisDb = redis.GetDatabase();
                    var cachedVal = await redisDb.StringGetAsync(cacheKey);
                    if (cachedVal.HasValue)
                    {
                        cached = JsonSerializer.Deserialize<CachedLink>(cachedVal.ToString());
                    }
                }
                catch
                {
                    // Ignora erro se o Redis não estiver acessível
                }
            }

            Guid linkId;
            string originalUrl;

            if (cached != null)
            {
                bool isExpired = cached.ExpiresAt.HasValue && cached.ExpiresAt.Value <= DateTimeOffset.UtcNow;
                if (!cached.IsActive || isExpired)
                {
                    if (redis != null)
                    {
                        _ = Task.Run(async () =>
                        {
                            try
                            {
                                var redisDb = redis.GetDatabase();
                                await redisDb.KeyDeleteAsync(cacheKey);
                            }
                            catch { }
                        });
                    }
                    return Results.Content(ErrorPages.LinkExpiredOrInactive(slug), "text/html; charset=utf-8", statusCode: StatusCodes.Status404NotFound);
                }

                linkId = cached.Id;
                originalUrl = cached.OriginalUrl;
            }
            else
            {
                var link = await db.Links
                    .AsNoTracking()
                    .FirstOrDefaultAsync(l => l.Slug == slug);

                if (link == null)
                {
                    return Results.Content(ErrorPages.LinkNotFound(slug), "text/html; charset=utf-8", statusCode: StatusCodes.Status404NotFound);
                }

                bool isExpired = link.ExpiresAt.HasValue && link.ExpiresAt.Value <= DateTimeOffset.UtcNow;
                if (!link.IsActive || isExpired)
                {
                    return Results.Content(ErrorPages.LinkExpiredOrInactive(slug), "text/html; charset=utf-8", statusCode: StatusCodes.Status404NotFound);
                }

                linkId = link.Id;
                originalUrl = link.OriginalUrl;

                cached = new CachedLink(linkId, originalUrl, link.IsActive, link.ExpiresAt);

                if (redis != null)
                {
                    try
                    {
                        var redisDb = redis.GetDatabase();
                        TimeSpan expiry = TimeSpan.FromHours(24);
                        if (link.ExpiresAt.HasValue)
                        {
                            var remaining = link.ExpiresAt.Value - DateTimeOffset.UtcNow;
                            if (remaining > TimeSpan.Zero && remaining < expiry)
                            {
                                expiry = remaining;
                            }
                        }
                        await redisDb.StringSetAsync(cacheKey, JsonSerializer.Serialize(cached), expiry);
                    }
                    catch
                    {
                        // Ignora falha de gravação no cache Redis
                    }
                }
            }

            string? referrer = httpContext.Request.Headers.Referer.ToString();
            if (string.IsNullOrWhiteSpace(referrer)) referrer = null;

            string? userAgent = httpContext.Request.Headers.UserAgent.ToString();
            if (string.IsNullOrWhiteSpace(userAgent)) userAgent = null;

            string deviceType = DeviceDetector.DetectDeviceType(userAgent);

            _ = clickQueue.EnqueueAsync(new Click
            {
                Id = Guid.NewGuid(),
                LinkId = linkId,
                Timestamp = DateTimeOffset.UtcNow,
                Referrer = referrer,
                UserAgent = userAgent,
                DeviceType = deviceType
            });

            return Results.Redirect(originalUrl, permanent: false);
        })
        .WithName("RedirectLink");

        // Criação de link curto com validação e proteção SSRF
        group.MapPost("/api/links", async Task<IResult> (
            CreateLinkRequest request,
            IValidator<CreateLinkRequest> validator,
            LinkPulseDbContext db,
            [FromServices] IConnectionMultiplexer? redis) =>
        {
            var validationResult = await validator.ValidateAsync(request);
            if (!validationResult.IsValid)
            {
                return Results.ValidationProblem(validationResult.ToDictionary());
            }

            string slug;

            if (!string.IsNullOrWhiteSpace(request.CustomSlug))
            {
                slug = request.CustomSlug.Trim();
                bool exists = await db.Links.AnyAsync(l => l.Slug == slug);
                if (exists)
                {
                    return Results.Conflict(new ProblemDetails
                    {
                        Status = StatusCodes.Status409Conflict,
                        Title = "Slug em uso",
                        Detail = $"O slug customizado '{slug}' já está sendo utilizado."
                    });
                }
            }
            else
            {
                int retries = 0;
                do
                {
                    slug = SlugGenerator.Generate(7);
                    retries++;
                } while (await db.Links.AnyAsync(l => l.Slug == slug) && retries < 10);
            }

            var link = new Link
            {
                Id = Guid.NewGuid(),
                Slug = slug,
                OriginalUrl = UrlSecurityValidator.NormalizeUrl(request.OriginalUrl),
                CreatedAt = DateTimeOffset.UtcNow,
                ExpiresAt = request.ExpiresAt,
                IsActive = true
            };

            db.Links.Add(link);
            await db.SaveChangesAsync();

            var dto = new LinkDto(
                link.Id,
                link.Slug,
                link.OriginalUrl,
                link.CreatedAt,
                link.ExpiresAt,
                link.IsActive,
                TotalClicks: 0
            );

            return Results.Created($"/api/links/{link.Slug}/stats", dto);
        })
        .RequireRateLimiting("LinkCreationPolicy")
        .WithName("CreateLink");

        // Listagem paginada de links
        group.MapGet("/api/links", async Task<IResult> (
            LinkPulseDbContext db,
            int page = 1,
            int pageSize = 10) =>
        {
            page = Math.Max(1, page);
            pageSize = Math.Clamp(pageSize, 1, 50);

            var query = db.Links.AsNoTracking();
            int totalCount = await query.CountAsync();
            int totalPages = (int)Math.Ceiling(totalCount / (double)pageSize);

            var items = await query
                .OrderByDescending(l => l.CreatedAt)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .Select(l => new LinkDto(
                    l.Id,
                    l.Slug,
                    l.OriginalUrl,
                    l.CreatedAt,
                    l.ExpiresAt,
                    l.IsActive,
                    l.Clicks.Count()
                ))
                .ToListAsync();

            return Results.Ok(new PagedResult<LinkDto>(items, totalCount, page, pageSize, totalPages));
        })
        .RequireRateLimiting("ApiManagementPolicy")
        .WithName("GetLinks");

        // Analíticas detalhadas do link (últimos 30 dias, referrers e dispositivos)
        group.MapGet("/api/links/{slug}/stats", async Task<IResult> (
            string slug,
            LinkPulseDbContext db) =>
        {
            var link = await db.Links
                .AsNoTracking()
                .Include(l => l.Clicks)
                .FirstOrDefaultAsync(l => l.Slug == slug);

            if (link == null)
            {
                return Results.NotFound();
            }

            int totalClicks = link.Clicks.Count;
            var thirtyDaysAgo = DateTimeOffset.UtcNow.Date.AddDays(-29);

            var rawClicksByDay = link.Clicks
                .Where(c => c.Timestamp.Date >= thirtyDaysAgo)
                .GroupBy(c => c.Timestamp.Date.ToString("yyyy-MM-dd"))
                .ToDictionary(g => g.Key, g => g.Count());

            var clicksByDay = new List<ClickByDayDto>();
            for (int i = 29; i >= 0; i--)
            {
                var dateStr = DateTimeOffset.UtcNow.Date.AddDays(-i).ToString("yyyy-MM-dd");
                clicksByDay.Add(new ClickByDayDto(dateStr, rawClicksByDay.GetValueOrDefault(dateStr, 0)));
            }

            var topReferrers = link.Clicks
                .GroupBy(c => string.IsNullOrWhiteSpace(c.Referrer) ? "Direto / Desconhecido" : c.Referrer)
                .OrderByDescending(g => g.Count())
                .Take(5)
                .Select(g => new ReferrerDto(g.Key, g.Count()))
                .ToList();

            var deviceBreakdown = link.Clicks
                .GroupBy(c => string.IsNullOrWhiteSpace(c.DeviceType) ? "Desconhecido" : c.DeviceType)
                .OrderByDescending(g => g.Count())
                .Select(g => new DeviceBreakdownDto(g.Key, g.Count()))
                .ToList();

            return Results.Ok(new LinkStatsDto(
                link.Slug,
                link.OriginalUrl,
                link.CreatedAt,
                link.ExpiresAt,
                link.IsActive,
                totalClicks,
                clicksByDay,
                topReferrers,
                deviceBreakdown
            ));
        })
        .RequireRateLimiting("ApiManagementPolicy")
        .WithName("GetLinkStats");

        // Alternar status ativo/inativo (desativar/reativar link sem apagar)
        group.MapPatch("/api/links/{slug}/toggle", async Task<IResult> (
            string slug,
            LinkPulseDbContext db,
            [FromServices] IConnectionMultiplexer? redis) =>
        {
            var link = await db.Links.Include(l => l.Clicks).FirstOrDefaultAsync(l => l.Slug == slug);
            if (link == null)
            {
                return Results.NotFound();
            }

            link.IsActive = !link.IsActive;
            await db.SaveChangesAsync();

            if (redis != null)
            {
                _ = Task.Run(async () =>
                {
                    try
                    {
                        var redisDb = redis.GetDatabase();
                        await redisDb.KeyDeleteAsync($"slug:{slug}");
                    }
                    catch { }
                });
            }

            var dto = new LinkDto(
                link.Id,
                link.Slug,
                link.OriginalUrl,
                link.CreatedAt,
                link.ExpiresAt,
                link.IsActive,
                link.Clicks.Count
            );

            return Results.Ok(dto);
        })
        .RequireRateLimiting("ApiManagementPolicy")
        .WithName("ToggleLinkActive");

        // Atualizar / Estender data de expiração ou reativar link expirado
        group.MapPatch("/api/links/{slug}/expiration", async Task<IResult> (
            string slug,
            UpdateExpirationRequest request,
            LinkPulseDbContext db,
            [FromServices] IConnectionMultiplexer? redis) =>
        {
            var link = await db.Links.Include(l => l.Clicks).FirstOrDefaultAsync(l => l.Slug == slug);
            if (link == null)
            {
                return Results.NotFound();
            }

            if (request.ExpiresAt.HasValue && request.ExpiresAt.Value <= DateTimeOffset.UtcNow)
            {
                return Results.BadRequest(new { detail = "A nova data de expiração deve ser no futuro." });
            }

            link.ExpiresAt = request.ExpiresAt;
            link.IsActive = true;
            await db.SaveChangesAsync();

            if (redis != null)
            {
                _ = Task.Run(async () =>
                {
                    try
                    {
                        var redisDb = redis.GetDatabase();
                        await redisDb.KeyDeleteAsync($"slug:{slug}");
                    }
                    catch { }
                });
            }

            var dto = new LinkDto(
                link.Id,
                link.Slug,
                link.OriginalUrl,
                link.CreatedAt,
                link.ExpiresAt,
                link.IsActive,
                link.Clicks.Count
            );

            return Results.Ok(dto);
        })
        .RequireRateLimiting("ApiManagementPolicy")
        .WithName("UpdateLinkExpiration");

        // Exclusão individual de link e invalidação do cache no Redis
        group.MapDelete("/api/links/{slug}", async Task<IResult> (
            string slug,
            LinkPulseDbContext db,
            [FromServices] IConnectionMultiplexer? redis) =>
        {
            var link = await db.Links.FirstOrDefaultAsync(l => l.Slug == slug);
            if (link == null)
            {
                return Results.NotFound();
            }

            db.Links.Remove(link);
            await db.SaveChangesAsync();

            if (redis != null)
            {
                _ = Task.Run(async () =>
                {
                    try
                    {
                        var redisDb = redis.GetDatabase();
                        await redisDb.KeyDeleteAsync($"slug:{slug}");
                    }
                    catch { }
                });
            }

            return Results.NoContent();
        })
        .RequireRateLimiting("ApiManagementPolicy")
        .WithName("DeleteLink");

        // Exclusão de todo o histórico de links (requer confirmação explícita ?confirm=true)
        group.MapDelete("/api/links/clear-all", async Task<IResult> (
            [FromQuery] bool? confirm,
            LinkPulseDbContext db,
            [FromServices] IConnectionMultiplexer? redis) =>
        {
            if (confirm != true)
            {
                return Results.BadRequest(new ProblemDetails
                {
                    Status = StatusCodes.Status400BadRequest,
                    Title = "Confirmação necessária",
                    Detail = "Para excluir todo o histórico de links e cliques, inclua o parâmetro '?confirm=true' na requisição."
                });
            }

            db.Clicks.RemoveRange(db.Clicks);
            db.Links.RemoveRange(db.Links);
            await db.SaveChangesAsync();

            if (redis != null)
            {
                _ = Task.Run(async () =>
                {
                    try
                    {
                        var endpoints = redis.GetEndPoints();
                        foreach (var ep in endpoints)
                        {
                            var server = redis.GetServer(ep);
                            await server.FlushDatabaseAsync();
                        }
                    }
                    catch { }
                });
            }

            return Results.NoContent();
        })
        .RequireRateLimiting("ApiManagementPolicy")
        .WithName("ClearAllLinks");

        return routes;
    }
}