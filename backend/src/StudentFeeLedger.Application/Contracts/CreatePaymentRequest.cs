namespace StudentFeeLedger.Application.Contracts;

/// <summary>Request to record a payment for a student.</summary>
public sealed record CreatePaymentRequest(Guid BranchId, int Amount, DateTimeOffset? ReceivedAt);
