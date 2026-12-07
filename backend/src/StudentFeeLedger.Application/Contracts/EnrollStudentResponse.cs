namespace StudentFeeLedger.Application.Contracts;

/// <summary>Enrollment result with the saved fee snapshot.</summary>
public sealed record EnrollStudentResponse(
    Guid Id,
    string Name,
    string Mobile,
    int TotalFee,
    int TotalDiscount,
    int TotalPayable,
    IReadOnlyList<StudentCourseResponse> Courses);
