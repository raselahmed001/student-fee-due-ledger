namespace StudentFeeLedger.Application.Contracts;

/// <summary>Course name and required, non-negative fee included when creating a program.</summary>
public sealed record CreateCourseRequest(string Name, int? Fee);
