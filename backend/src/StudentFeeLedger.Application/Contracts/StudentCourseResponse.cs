namespace StudentFeeLedger.Application.Contracts;

public sealed record StudentCourseResponse(string CourseName, int Fee, int Discount, int Payable);
