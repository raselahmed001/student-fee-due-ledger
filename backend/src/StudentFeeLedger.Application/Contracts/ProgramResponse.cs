namespace StudentFeeLedger.Application.Contracts;

/// <summary>Program details with its current course fees.</summary>
public sealed record ProgramResponse(Guid Id, string Name, IReadOnlyList<CourseResponse> Courses);
