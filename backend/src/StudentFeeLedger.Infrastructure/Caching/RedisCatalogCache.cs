using System.Text.Json;
using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Logging;
using StudentFeeLedger.Application.Abstractions;

namespace StudentFeeLedger.Infrastructure.Caching;

/// <summary>Redis implementation of <see cref="ICatalogCache"/> with a two-minute lifetime.</summary>
public sealed class RedisCatalogCache(IDistributedCache cache, ILogger<RedisCatalogCache> logger) : ICatalogCache
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    public async Task<T> GetOrCreateAsync<T>(string key, Func<Task<T>> factory, CancellationToken ct)
    {
        try
        {
            var cached = await cache.GetStringAsync(key, ct);
            if (cached is not null && JsonSerializer.Deserialize<T>(cached, JsonOptions) is { } hit)
            {
                return hit;
            }
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            logger.LogWarning(exception, "Cache read failed for {Key}; using the database.", key);
            return await factory();
        }

        var value = await factory();
        try
        {
            await cache.SetStringAsync(key, JsonSerializer.Serialize(value, JsonOptions),
                new DistributedCacheEntryOptions { AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(2) }, ct);
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            logger.LogWarning(exception, "Cache write failed for {Key}.", key);
        }

        return value;
    }

    // Called after the database commit, so a cache failure must not turn a saved change into an error.
    public async Task InvalidateAsync(string key)
    {
        try
        {
            await cache.RemoveAsync(key, CancellationToken.None);
        }
        catch (Exception exception)
        {
            logger.LogWarning(exception, "Cache invalidation failed for {Key}.", key);
        }
    }
}
