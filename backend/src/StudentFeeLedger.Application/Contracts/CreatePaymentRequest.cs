namespace StudentFeeLedger.Application.Contracts;

public sealed record CreatePaymentRequest(Guid BranchId, int Amount, DateTimeOffset? ReceivedAt);
