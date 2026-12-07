namespace StudentFeeLedger.Domain.Entities;

public sealed class Payment
{
    public Guid Id { get; set; }
    public Guid StudentId { get; set; }
    public Guid BranchId { get; set; }
    public int Amount { get; set; }
    public string ReceiptNumber { get; set; } = "";
    public DateTimeOffset ReceivedAt { get; set; }
    public Reversal? Reversal { get; set; }
}
