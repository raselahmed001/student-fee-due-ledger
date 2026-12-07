namespace StudentFeeLedger.Application.Contracts;

/// <summary>One payment or reversal entry in the daily collection report.</summary>
public sealed record CollectionEntry(
    string Type,
    string ReceiptNumber,
    Guid PaymentId,
    Guid StudentId,
    string StudentName,
    int Amount,
    DateTimeOffset OccurredAt,
    string? Reason);
