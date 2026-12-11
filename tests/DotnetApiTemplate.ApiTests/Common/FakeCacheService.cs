using DotnetApiTemplate.Application.Common.Caching;
using DotnetApiTemplate.Application.Common.Interfaces;
using System.Collections.Concurrent;
using System.Text.Json;

namespace DotnetApiTemplate.ApiTests.Common;

public sealed class FakeCacheService : ICacheService
{
    private readonly ConcurrentDictionary<string, CacheEntry> _cache = new();

    public bool IsAvailable { get; set; } = true;

    public Task<CacheResult<T>> GetAsync<T>(string key, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        if (!IsAvailable)
            return Task.FromResult(new CacheResult<T>(default, false));

        if (!_cache.TryGetValue(key, out var entry))
            return Task.FromResult(new CacheResult<T>(default, true));

        if (entry.Expiration <= DateTimeOffset.UtcNow)
        {
            _cache.TryRemove(key, out _);
            return Task.FromResult(new CacheResult<T>(default, true));
        }

        var value = JsonSerializer.Deserialize<T>(entry.Value);

        return Task.FromResult(new CacheResult<T>(value, true));
    }

    public Task<bool> SetAsync<T>(string key, T value, TimeSpan expiration, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        if (!IsAvailable)
            return Task.FromResult(false);

        var entry = new CacheEntry(
            JsonSerializer.Serialize(value),
            DateTimeOffset.UtcNow.Add(expiration));

        _cache[key] = entry;

        return Task.FromResult(true);
    }

    public Task<bool> RemoveAsync(string key, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        if (!IsAvailable)
            return Task.FromResult(false);

        return Task.FromResult(_cache.TryRemove(key, out _));
    }

    public Task<bool> IsAvailableAsync(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        return Task.FromResult(IsAvailable);
    }

    public void Clear()
    {
        _cache.Clear();
    }

    private sealed record CacheEntry(string Value, DateTimeOffset Expiration);
}
