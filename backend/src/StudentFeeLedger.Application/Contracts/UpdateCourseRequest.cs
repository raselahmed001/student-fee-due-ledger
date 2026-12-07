namespace StudentFeeLedger.Application.Contracts;

/// <summary>Request to update a course's required, non-negative current fee.</summary>
public sealed record UpdateCourseRequest(int? Fee);
