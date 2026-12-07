namespace StudentFeeLedger.Domain.Entities;

public sealed class TrainingProgram
{
    public Guid Id { get; set; }
    public string Name { get; set; } = "";
    public List<Course> Courses { get; set; } = [];
}
