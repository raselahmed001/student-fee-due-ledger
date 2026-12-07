namespace StudentFeeLedger.Application.Abstractions;

/// <summary>An optional cache: implementations must not fail a request when the cache is down.</summary>
public interface ICatalogCache
{
    Task<T> GetOrCreateAsync<T>(string key, Func<Task<T>> factory, CancellationToken ct);
    Task InvalidateAsync(string key);
}
