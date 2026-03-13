using System.Collections.Concurrent;
using AtmApi.Application.Services;
using Microsoft.Extensions.Caching.Memory;

namespace AtmApi.Infrastructure.Services;

/// <summary>
/// ICacheService implementation backed by IMemoryCache.
/// Tracks active keys to support prefix-based invalidation.
/// Migration path to Redis: implement ICacheService with IDistributedCache
/// and swap the registration in DI — no changes to handlers or endpoints.
/// </summary>
public class MemoryCacheService(IMemoryCache cache) : ICacheService
{
    private readonly ConcurrentDictionary<string, bool> _keys = new();

    public Task<T?> GetAsync<T>(string key)
    {
        cache.TryGetValue(key, out T? value);
        return Task.FromResult(value);
    }

    public Task SetAsync<T>(string key, T value, TimeSpan ttl)
    {
        _keys.TryAdd(key, true);
        cache.Set(key, value, ttl);
        return Task.CompletedTask;
    }

    public Task RemoveByPrefixAsync(string prefix)
    {
        var matching = _keys.Keys.Where(k => k.StartsWith(prefix)).ToList();
        foreach (var key in matching)
        {
            cache.Remove(key);
            _keys.TryRemove(key, out _);
        }
        return Task.CompletedTask;
    }
}
