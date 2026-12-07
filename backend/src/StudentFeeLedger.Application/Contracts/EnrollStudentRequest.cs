namespace StudentFeeLedger.Application.Contracts;

public sealed record EnrollStudentRequest(
    string Name,
    string Mobile,
    Guid BranchId,
    Guid ProgramId,
    List<Guid> CourseIds,
    decimal DiscountPercent);
