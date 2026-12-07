namespace StudentFeeLedger.Application.Contracts;

public sealed record PaymentReversalResponse(Guid Id, bool Reversed);
