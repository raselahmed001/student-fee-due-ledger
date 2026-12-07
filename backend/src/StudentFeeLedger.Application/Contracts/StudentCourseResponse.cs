namespace StudentFeeLedger.Application.Contracts;

/// <summary>Fee snapshot for one course in a student's enrollment.</summary>
public sealed record StudentCourseResponse(string CourseName, int Fee, int Discount, int Payable);
