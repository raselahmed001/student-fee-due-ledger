namespace StudentFeeLedger.Application.Contracts;

public sealed record CollectionEntry(
    string Type,
    string ReceiptNumber,
    Guid PaymentId,
    Guid StudentId,
    string StudentName,
    int Amount,
    DateTimeOffset OccurredAt,
    string? Reason);
