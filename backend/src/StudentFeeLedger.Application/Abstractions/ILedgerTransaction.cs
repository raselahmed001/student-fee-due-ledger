namespace StudentFeeLedger.Application.Abstractions;

public interface ILedgerTransaction : IAsyncDisposable
{
    Task CommitAsync(CancellationToken ct);
}
