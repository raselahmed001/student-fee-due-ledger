namespace StudentFeeLedger.Domain.Entities;

public sealed class StudentCourse
{
    public Guid Id { get; set; }
    public Guid StudentId { get; set; }
    public string CourseName { get; set; } = "";
    public int Fee { get; set; }
    public int Discount { get; set; }
    public int Payable { get; set; }
}
