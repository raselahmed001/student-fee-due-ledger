namespace StudentFeeLedger.Domain.Entities;

public sealed class Student
{
    public Guid Id { get; set; }
    public Guid BranchId { get; set; }
    public Guid ProgramId { get; set; }
    public string Name { get; set; } = "";
    public string Mobile { get; set; } = "";
    public decimal DiscountPercent { get; set; }
    public int TotalFee { get; set; }
    public int TotalDiscount { get; set; }
    public int TotalPayable { get; set; }
    public DateTimeOffset EnrolledAt { get; set; }
    public List<StudentCourse> Courses { get; set; } = [];
    public List<Payment> Payments { get; set; } = [];
}
