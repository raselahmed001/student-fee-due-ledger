namespace StudentFeeLedger.Application.Contracts;

/// <summary>Reason to append a reversal for a payment.</summary>
public sealed record ReversePaymentRequest(string Reason);
