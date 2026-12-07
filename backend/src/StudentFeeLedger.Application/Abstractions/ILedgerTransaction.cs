namespace StudentFeeLedger.Application.Abstractions;

/// <summary>Rolls back on dispose unless committed.</summary>
public interface ILedgerTransaction : IAsyncDisposable
{
    Task CommitAsync(CancellationToken ct);
}
