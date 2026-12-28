using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace BankManagementAPI.Health;

public sealed class RedisHealthCheck : IHealthCheck
{
    private readonly IDistributedCache _cache;

    public RedisHealthCheck(IDistributedCache cache)
    {
        _cache = cache;
    }

    public async Task<HealthCheckResult> CheckHealthAsync(
        HealthCheckContext context,
        CancellationToken cancellationToken = default)
    {
        const string value = "redis-health-check";
        var key = $"health:redis:{Guid.NewGuid():N}";

        try
        {
            await _cache.SetStringAsync(
                key,
                value,
                new DistributedCacheEntryOptions
                {
                    AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(1)
                },
                cancellationToken);

            var storedValue = await _cache.GetStringAsync(
                key,
                cancellationToken);

            if (!string.Equals(storedValue, value, StringComparison.Ordinal))
            {
                return HealthCheckResult.Unhealthy(
                    "Redis did not return the expected cached value.");
            }

            await _cache.RemoveAsync(key, cancellationToken);

            return HealthCheckResult.Healthy(
                "Redis is reachable and supports cache writes and reads.");
        }
        catch (OperationCanceledException)
            when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception exception)
        {
            return HealthCheckResult.Unhealthy(
                "Redis health check failed.",
                exception);
        }
    }
}
