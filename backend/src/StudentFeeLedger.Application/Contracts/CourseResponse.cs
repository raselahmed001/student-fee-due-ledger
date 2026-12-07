namespace StudentFeeLedger.Application.Contracts;

/// <summary>Course details returned by the API.</summary>
public sealed record CourseResponse(Guid Id, string Name, int Fee);
