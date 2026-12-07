namespace StudentFeeLedger.Application.Contracts;

/// <summary>Payment receipt details, including any reversal information.</summary>
public sealed record PaymentResponse(
    Guid Id,
    Guid BranchId,
    string BranchName,
    int Amount,
    string ReceiptNumber,
    DateTimeOffset ReceivedAt,
    string? ReversalReason,
    DateTimeOffset? ReversedAt);
