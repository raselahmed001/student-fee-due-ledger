namespace StudentFeeLedger.Application.Contracts;

public sealed record ProgramResponse(Guid Id, string Name, IReadOnlyList<CourseResponse> Courses);
