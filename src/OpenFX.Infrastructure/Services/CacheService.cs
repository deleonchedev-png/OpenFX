using OpenFX.Application.Services;

namespace OpenFX.Infrastructure.Services;

public sealed class CacheService : ICacheService
{
    private readonly Dictionary<string, CacheEntry> _entries = new(StringComparer.OrdinalIgnoreCase);
    private readonly object _syncRoot = new();

    public bool TryGetValue<T>(string key, out T? value)
    {
        lock (_syncRoot)
        {
            if (_entries.TryGetValue(key, out var entry) && entry.ExpiresAt > DateTimeOffset.UtcNow && entry.Value is T typedValue)
            {
                value = typedValue;
                return true;
            }
        }

        value = default;
        return false;
    }

    public void Set<T>(string key, T value, TimeSpan duration)
    {
        lock (_syncRoot)
        {
            _entries[key] = new CacheEntry(value!, DateTimeOffset.UtcNow.Add(duration));
        }
    }

    public void Remove(string key)
    {
        lock (_syncRoot)
        {
            _entries.Remove(key);
        }
    }

    private sealed record CacheEntry(object Value, DateTimeOffset ExpiresAt);
}
