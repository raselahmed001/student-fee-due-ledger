namespace StudentFeeLedger.Application.Contracts;

/// <summary>Result of reversing a payment.</summary>
public sealed record PaymentReversalResponse(Guid Id, bool Reversed);
