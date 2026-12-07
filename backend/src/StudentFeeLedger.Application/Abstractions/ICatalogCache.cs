namespace StudentFeeLedger.Application.Abstractions;

// Implementations must not fail a request when the cache is down.
public interface ICatalogCache
{
    Task<T> GetOrCreateAsync<T>(string key, Func<Task<T>> factory, CancellationToken ct);
    Task InvalidateAsync(string key);
}
