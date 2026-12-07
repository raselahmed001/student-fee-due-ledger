namespace StudentFeeLedger.Application.Contracts;

public sealed record PaymentResponse(
    Guid Id,
    Guid BranchId,
    string BranchName,
    int Amount,
    string ReceiptNumber,
    DateTimeOffset ReceivedAt,
    string? ReversalReason,
    DateTimeOffset? ReversedAt);
