using StackExchange.Redis;
using System.Text.Json;

namespace LinkPulse.Server.Services;

public sealed record CachedLinkEntry(Guid Id, string OriginalUrl, bool IsActive, DateTimeOffset? ExpiresAt);

public sealed class LinkCache(ILogger<LinkCache> logger, IConnectionMultiplexer? redis = null)
{
    private const string KeyPrefix = "slug:";

    public async Task<CachedLinkEntry?> GetAsync(string slug)
    {
        if (redis is null)
            return null;

        try
        {
            var value = await redis.GetDatabase().StringGetAsync(GetKey(slug));
            return value.HasValue ? JsonSerializer.Deserialize<CachedLinkEntry>(value.ToString()) : null;
        }
        catch (Exception exception)
        {
            logger.LogWarning(exception, "Falha ao ler o slug {Slug} do Redis; usando o banco de dados.", slug);
            return null;
        }
    }

    public async Task SetAsync(string slug, CachedLinkEntry link)
    {
        if (redis is null)
            return;

        try
        {
            TimeSpan expiry = TimeSpan.FromHours(24);
            if (link.ExpiresAt is { } expiresAt)
            {
                var remaining = expiresAt - DateTimeOffset.UtcNow;
                if (remaining <= TimeSpan.Zero)
                    return;

                if (remaining < expiry)
                    expiry = remaining;
            }

            await redis.GetDatabase().StringSetAsync(GetKey(slug), JsonSerializer.Serialize(link), expiry);
        }
        catch (Exception exception)
        {
            logger.LogWarning(exception, "Falha ao armazenar o slug {Slug} no Redis.", slug);
        }
    }

    public async Task RemoveAsync(string slug)
    {
        if (redis is null)
            return;

        try
        {
            await redis.GetDatabase().KeyDeleteAsync(GetKey(slug));
        }
        catch (Exception exception)
        {
            logger.LogWarning(exception, "Falha ao invalidar o slug {Slug} no Redis.", slug);
        }
    }

    public async Task ClearAsync()
    {
        if (redis is null)
            return;

        try
        {
            var database = redis.GetDatabase();
            foreach (var endpoint in redis.GetEndPoints())
            {
                var server = redis.GetServer(endpoint);
                if (server.IsReplica)
                    continue;

                var batch = new List<RedisKey>(500);
                await foreach (var key in server.KeysAsync(database.Database, $"{KeyPrefix}*", pageSize: 500))
                {
                    batch.Add(key);
                    if (batch.Count == 500)
                    {
                        await DeleteKeysAsync(database, batch);
                        batch.Clear();
                    }
                }

                if (batch.Count > 0)
                    await DeleteKeysAsync(database, batch);
            }
        }
        catch (Exception exception)
        {
            logger.LogWarning(exception, "Falha ao limpar as chaves de links no Redis.");
        }
    }

    private static Task DeleteKeysAsync(IDatabase database, IEnumerable<RedisKey> keys) =>
        Task.WhenAll(keys.Select(key => database.KeyDeleteAsync(key)));

    private static RedisKey GetKey(string slug) => $"{KeyPrefix}{slug}";
}
