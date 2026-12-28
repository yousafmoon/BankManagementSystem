using Microsoft.Extensions.Caching.Distributed;

namespace BankManagementAPI.Tests;

internal sealed class TestDistributedCache : IDistributedCache
{
    private readonly Dictionary<string, CacheEntry> _entries = new();
    private readonly IList<string>? _events;

    public TestDistributedCache(IList<string>? events = null)
    {
        _events = events;
    }

    public bool ThrowOnGet { get; set; }
    public bool ThrowOnSet { get; set; }
    public bool ThrowOnRemove { get; set; }
    public HashSet<string> RemovedKeys { get; } = new();
    public DistributedCacheEntryOptions? LastSetOptions { get; private set; }

    public byte[]? Get(string key)
    {
        if (ThrowOnGet)
        {
            throw new InvalidOperationException("Test Redis read failure.");
        }

        if (!_entries.TryGetValue(key, out var entry))
        {
            return null;
        }

        if (entry.ExpiresAtUtc.HasValue && entry.ExpiresAtUtc.Value <= DateTimeOffset.UtcNow)
        {
            _entries.Remove(key);
            return null;
        }

        return entry.Value;
    }

    public Task<byte[]?> GetAsync(string key, CancellationToken token = default)
    {
        return Task.FromResult(Get(key));
    }

    public void Refresh(string key)
    {
    }

    public Task RefreshAsync(string key, CancellationToken token = default)
    {
        return Task.CompletedTask;
    }

    public void Remove(string key)
    {
        if (ThrowOnRemove)
        {
            throw new InvalidOperationException("Test Redis remove failure.");
        }

        RemovedKeys.Add(key);
        _events?.Add($"cache-remove:{key}");
        _entries.Remove(key);
    }

    public Task RemoveAsync(string key, CancellationToken token = default)
    {
        Remove(key);
        return Task.CompletedTask;
    }

    public void Set(string key, byte[] value, DistributedCacheEntryOptions options)
    {
        if (ThrowOnSet)
        {
            throw new InvalidOperationException("Test Redis write failure.");
        }

        LastSetOptions = options;
        var expiresAtUtc = options.AbsoluteExpirationRelativeToNow.HasValue
            ? DateTimeOffset.UtcNow.Add(options.AbsoluteExpirationRelativeToNow.Value)
            : options.AbsoluteExpiration;

        _entries[key] = new CacheEntry((byte[])value.Clone(), expiresAtUtc);
    }

    public Task SetAsync(
        string key,
        byte[] value,
        DistributedCacheEntryOptions options,
        CancellationToken token = default)
    {
        Set(key, value, options);
        return Task.CompletedTask;
    }

    private sealed record CacheEntry(byte[] Value, DateTimeOffset? ExpiresAtUtc);
}
