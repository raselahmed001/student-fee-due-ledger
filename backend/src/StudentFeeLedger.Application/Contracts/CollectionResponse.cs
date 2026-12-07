namespace StudentFeeLedger.Application.Contracts;

/// <summary>Daily collection totals and entries for a branch.</summary>
public sealed record CollectionResponse(
    Guid BranchId,
    string BranchName,
    DateOnly Date,
    int PaymentCount,
    int PaymentsReceived,
    int ReversalCount,
    int ReversedAmount,
    int NetCollection,
    IReadOnlyList<CollectionEntry> Entries);
