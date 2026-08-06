using FluentValidation;
using LinkPulse.Server.Data;
using LinkPulse.Server.Dtos;
using LinkPulse.Server.Models;
using LinkPulse.Server.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using StackExchange.Redis;

namespace LinkPulse.Server.Endpoints;

/// <summary>
/// Endpoints da API versionados sob /api/v1/.
/// </summary>
public static class LinkEndpointsV1
{
    public record CachedLink(Guid Id, string OriginalUrl, bool IsActive, DateTimeOffset? ExpiresAt);

    public static IEndpointRouteBuilder MapLinkEndpointsV1(this IEndpointRouteBuilder routes)
    {
        var group = routes.MapGroup("/api/v1")
            .WithTags("Links v1");

        // POST /api/v1/links — Criação de link curto
        group.MapPost("/links", async Task<IResult> (
            CreateLinkRequest request,
            IValidator<CreateLinkRequest> validator,
            LinkPulseDbContext db,
            [FromServices] IConnectionMultiplexer? redis) =>
        {
            var validationResult = await validator.ValidateAsync(request);
            if (!validationResult.IsValid)
                return Results.ValidationProblem(validationResult.ToDictionary());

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
                do { slug = SlugGenerator.Generate(7); retries++; }
                while (await db.Links.AnyAsync(l => l.Slug == slug) && retries < 10);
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

            var dto = new LinkDto(link.Id, link.Slug, link.OriginalUrl, link.CreatedAt, link.ExpiresAt, link.IsActive, 0);
            return Results.Created($"/api/v1/links/{link.Slug}/stats", dto);
        })
        .RequireRateLimiting("LinkCreationPolicy")
        .WithName("v1_CreateLink")
        .WithSummary("Cria um link curto")
        .WithDescription("Cria um novo link curto com slug automático ou customizado. Slug customizado retorna 409 se já existir.");

        // GET /api/v1/links — Listagem paginada
        group.MapGet("/links", async Task<IResult> (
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
                .Select(l => new LinkDto(l.Id, l.Slug, l.OriginalUrl, l.CreatedAt, l.ExpiresAt, l.IsActive, l.Clicks.Count()))
                .ToListAsync();

            return Results.Ok(new PagedResult<LinkDto>(items, totalCount, page, pageSize, totalPages));
        })
        .RequireRateLimiting("ApiManagementPolicy")
        .WithName("v1_GetLinks")
        .WithSummary("Lista links com paginação")
        .WithDescription("Retorna lista paginada de links. Parâmetros: page (padrão 1), pageSize (padrão 10, máximo 50).");

        // GET /api/v1/links/{slug}/stats — Analíticas
        group.MapGet("/links/{slug}/stats", async Task<IResult> (string slug, LinkPulseDbContext db) =>
        {
            var link = await db.Links.AsNoTracking().Include(l => l.Clicks).FirstOrDefaultAsync(l => l.Slug == slug);
            if (link == null) return Results.NotFound();

            int totalClicks = link.Clicks.Count;
            var thirtyDaysAgo = DateTimeOffset.UtcNow.Date.AddDays(-29);

            var rawClicksByDay = link.Clicks
                .Where(c => c.Timestamp.Date >= thirtyDaysAgo)
                .GroupBy(c => c.Timestamp.Date.ToString("yyyy-MM-dd"))
                .ToDictionary(g => g.Key, g => g.Count());

            var clicksByDay = Enumerable.Range(0, 30)
                .Select(i => DateTimeOffset.UtcNow.Date.AddDays(-29 + i).ToString("yyyy-MM-dd"))
                .Select(date => new ClickByDayDto(date, rawClicksByDay.GetValueOrDefault(date, 0)))
                .ToList();

            var topReferrers = link.Clicks
                .GroupBy(c => string.IsNullOrWhiteSpace(c.Referrer) ? "Direto / Desconhecido" : c.Referrer)
                .OrderByDescending(g => g.Count()).Take(5)
                .Select(g => new ReferrerDto(g.Key, g.Count())).ToList();

            var deviceBreakdown = link.Clicks
                .GroupBy(c => string.IsNullOrWhiteSpace(c.DeviceType) ? "Desconhecido" : c.DeviceType)
                .OrderByDescending(g => g.Count())
                .Select(g => new DeviceBreakdownDto(g.Key, g.Count())).ToList();

            return Results.Ok(new LinkStatsDto(link.Slug, link.OriginalUrl, link.CreatedAt, link.ExpiresAt, link.IsActive, totalClicks, clicksByDay, topReferrers, deviceBreakdown));
        })
        .RequireRateLimiting("ApiManagementPolicy")
        .WithName("v1_GetLinkStats")
        .WithSummary("Analíticas do link")
        .WithDescription("Retorna cliques dos últimos 30 dias, top referrers e breakdown por dispositivo.");

        // PATCH /api/v1/links/{slug}/toggle — Ativar/Desativar
        group.MapPatch("/links/{slug}/toggle", async Task<IResult> (string slug, LinkPulseDbContext db, [FromServices] IConnectionMultiplexer? redis) =>
        {
            var link = await db.Links.Include(l => l.Clicks).FirstOrDefaultAsync(l => l.Slug == slug);
            if (link == null) return Results.NotFound();

            link.IsActive = !link.IsActive;
            await db.SaveChangesAsync();
            await InvalidateCacheAsync(redis, slug);

            var dto = new LinkDto(link.Id, link.Slug, link.OriginalUrl, link.CreatedAt, link.ExpiresAt, link.IsActive, link.Clicks.Count);
            return Results.Ok(dto);
        })
        .RequireRateLimiting("ApiManagementPolicy")
        .WithName("v1_ToggleLinkActive")
        .WithSummary("Ativa ou desativa um link")
        .WithDescription("Alterna o status IsActive do link. Invalida o cache Redis imediatamente.");

        // PATCH /api/v1/links/{slug}/expiration — Atualizar expiração
        group.MapPatch("/links/{slug}/expiration", async Task<IResult> (string slug, UpdateExpirationRequest request, LinkPulseDbContext db, [FromServices] IConnectionMultiplexer? redis) =>
        {
            var link = await db.Links.Include(l => l.Clicks).FirstOrDefaultAsync(l => l.Slug == slug);
            if (link == null) return Results.NotFound();

            if (request.ExpiresAt.HasValue && request.ExpiresAt.Value <= DateTimeOffset.UtcNow)
                return Results.BadRequest(new ProblemDetails { Detail = "A nova data de expiração deve ser no futuro." });

            link.ExpiresAt = request.ExpiresAt;
            link.IsActive = true;
            await db.SaveChangesAsync();
            await InvalidateCacheAsync(redis, slug);

            var dto = new LinkDto(link.Id, link.Slug, link.OriginalUrl, link.CreatedAt, link.ExpiresAt, link.IsActive, link.Clicks.Count);
            return Results.Ok(dto);
        })
        .RequireRateLimiting("ApiManagementPolicy")
        .WithName("v1_UpdateLinkExpiration")
        .WithSummary("Atualiza data de expiração")
        .WithDescription("Define nova data de expiração (deve ser futura). Reativa o link automaticamente.");

        // DELETE /api/v1/links/{slug} — Excluir link
        group.MapDelete("/links/{slug}", async Task<IResult> (string slug, LinkPulseDbContext db, [FromServices] IConnectionMultiplexer? redis) =>
        {
            var link = await db.Links.FirstOrDefaultAsync(l => l.Slug == slug);
            if (link == null) return Results.NotFound();

            db.Links.Remove(link);
            await db.SaveChangesAsync();
            await InvalidateCacheAsync(redis, slug);

            return Results.NoContent();
        })
        .RequireRateLimiting("ApiManagementPolicy")
        .WithName("v1_DeleteLink")
        .WithSummary("Exclui um link")
        .WithDescription("Remove permanentemente o link e todo seu histórico de cliques.");

        // DELETE /api/v1/links/clear-all — Limpar tudo
        group.MapDelete("/links/clear-all", async Task<IResult> ([FromQuery] bool? confirm, LinkPulseDbContext db, [FromServices] IConnectionMultiplexer? redis) =>
        {
            if (confirm != true)
                return Results.BadRequest(new ProblemDetails
                {
                    Status = 400,
                    Title = "Confirmação necessária",
                    Detail = "Inclua '?confirm=true' na requisição para confirmar a exclusão de todos os links."
                });

            db.Clicks.RemoveRange(db.Clicks);
            db.Links.RemoveRange(db.Links);
            await db.SaveChangesAsync();

            if (redis != null)
            {
                _ = Task.Run(async () =>
                {
                    try
                    {
                        foreach (var ep in redis.GetEndPoints())
                            await redis.GetServer(ep).FlushDatabaseAsync();
                    }
                    catch { }
                });
            }

            return Results.NoContent();
        })
        .RequireRateLimiting("ApiManagementPolicy")
        .WithName("v1_ClearAllLinks")
        .WithSummary("Remove todos os links")
        .WithDescription("Operação destrutiva. Requer ?confirm=true. Esvazia o banco e o cache Redis.");

        return routes;
    }

    private static Task InvalidateCacheAsync(IConnectionMultiplexer? redis, string slug)
    {
        if (redis == null) return Task.CompletedTask;

        return Task.Run(async () =>
        {
            try { await redis.GetDatabase().KeyDeleteAsync($"slug:{slug}"); }
            catch { }
        });
    }
}
