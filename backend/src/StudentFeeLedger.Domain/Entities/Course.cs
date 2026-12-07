namespace StudentFeeLedger.Domain.Entities;

public sealed class Course
{
    public Guid Id { get; set; }
    public Guid ProgramId { get; set; }
    public TrainingProgram Program { get; set; } = null!;
    public string Name { get; set; } = "";
    public int Fee { get; set; }
}
