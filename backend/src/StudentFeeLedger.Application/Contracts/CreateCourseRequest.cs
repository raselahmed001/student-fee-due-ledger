namespace StudentFeeLedger.Application.Contracts;

public sealed record CreateCourseRequest(string Name, int? Fee);
