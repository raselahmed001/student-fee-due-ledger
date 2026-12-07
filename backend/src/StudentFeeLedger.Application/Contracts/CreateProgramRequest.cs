namespace StudentFeeLedger.Application.Contracts;

/// <summary>Request to create a program and its initial courses.</summary>
public sealed record CreateProgramRequest(string Name, List<CreateCourseRequest> Courses);
