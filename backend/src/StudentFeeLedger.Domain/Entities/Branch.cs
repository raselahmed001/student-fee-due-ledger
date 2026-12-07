namespace StudentFeeLedger.Domain.Entities;

public sealed class Branch
{
    public Guid Id { get; set; }
    public string Name { get; set; } = "";
    public int BranchCode { get; set; }
    public long NextReceiptSequence { get; set; } = 1;
}
