namespace StudentFeeLedger.Application.Contracts;

/// <summary>Student details and selected courses for enrollment.</summary>
public sealed record EnrollStudentRequest(
    string Name,
    string Mobile,
    Guid BranchId,
    Guid ProgramId,
    List<Guid> CourseIds,
    decimal DiscountPercent);
