using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Logging;
using System.Text.Json;

namespace BankManagementAPI.Caching;

public static class AdminDashboardCache
{
    public const string SummaryKey = "admin-dashboard:summary";
    public const string RecentTransactionsKey = "admin-dashboard:recent-transactions";
    private const int CacheVersion = 1;

    public static async Task<T?> TryGetAsync<T>(
        IDistributedCache? cache,
        string key,
        ILogger? logger,
        CancellationToken cancellationToken = default)
        where T : class
    {
        if (cache == null)
        {
            return null;
        }

        try
        {
            var json = await cache.GetStringAsync(key, cancellationToken);

            if (string.IsNullOrWhiteSpace(json))
            {
                return null;
            }

            var envelope = JsonSerializer.Deserialize<CacheEnvelope<T>>(json);

            if (envelope == null || envelope.Version != CacheVersion || envelope.Value == null)
            {
                await TryRemoveAsync(cache, key, logger, cancellationToken);
                return null;
            }

            return envelope.Value;
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (JsonException exception)
        {
            await TryRemoveAsync(cache, key, logger, cancellationToken);
            logger?.LogWarning(exception, "Invalid Redis cache JSON at key {CacheKey}", key);
            return null;
        }
        catch (Exception exception)
        {
            logger?.LogWarning(exception, "Redis cache read failed for key {CacheKey}; falling back to SQL Server", key);
            return null;
        }
    }

    public static async Task TrySetAsync<T>(
        IDistributedCache? cache,
        string key,
        T value,
        ILogger? logger,
        CancellationToken cancellationToken = default)
        where T : class
    {
        if (cache == null)
        {
            return;
        }

        try
        {
            var json = JsonSerializer.Serialize(
                new CacheEnvelope<T>(CacheVersion, value));

            await cache.SetStringAsync(
                key,
                json,
                new DistributedCacheEntryOptions
                {
                    AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(5)
                },
                cancellationToken);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception exception)
        {
            logger?.LogWarning(exception, "Redis cache write failed for key {CacheKey}", key);
        }
    }

    public static Task RemoveSummaryAsync(
        IDistributedCache? cache,
        ILogger? logger,
        CancellationToken cancellationToken = default)
    {
        return TryRemoveAsync(cache, SummaryKey, logger, cancellationToken);
    }

    public static async Task RemoveAllAsync(
        IDistributedCache? cache,
        ILogger? logger,
        CancellationToken cancellationToken = default)
    {
        await TryRemoveAsync(cache, SummaryKey, logger, cancellationToken);
        await TryRemoveAsync(cache, RecentTransactionsKey, logger, cancellationToken);
    }

    private static async Task TryRemoveAsync(
        IDistributedCache? cache,
        string key,
        ILogger? logger,
        CancellationToken cancellationToken)
    {
        if (cache == null)
        {
            return;
        }

        try
        {
            await cache.RemoveAsync(key, cancellationToken);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception exception)
        {
            logger?.LogWarning(exception, "Redis cache invalidation failed for key {CacheKey}", key);
        }
    }

    private sealed record CacheEnvelope<T>(int Version, T Value);
}
