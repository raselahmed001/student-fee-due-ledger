namespace StudentFeeLedger.Application.Contracts;

public sealed record EnrollStudentResponse(
    Guid Id,
    string Name,
    string Mobile,
    int TotalFee,
    int TotalDiscount,
    int TotalPayable,
    IReadOnlyList<StudentCourseResponse> Courses);
