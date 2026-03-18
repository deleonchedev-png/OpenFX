namespace OpenFX.Application.Services;

public interface ICacheService
{
    bool TryGetValue<T>(string key, out T? value);
    void Set<T>(string key, T value, TimeSpan duration);
    void Remove(string key);
}
