namespace StudentFeeLedger.Domain.Entities;

public sealed class Reversal
{
    public Guid Id { get; set; }
    public Guid PaymentId { get; set; }
    public Payment Payment { get; set; } = null!;
    public string Reason { get; set; } = "";
    public DateTimeOffset ReversedAt { get; set; }
}
