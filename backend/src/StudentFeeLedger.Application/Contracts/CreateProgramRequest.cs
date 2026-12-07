namespace StudentFeeLedger.Application.Contracts;

public sealed record CreateProgramRequest(string Name, List<CreateCourseRequest> Courses);
