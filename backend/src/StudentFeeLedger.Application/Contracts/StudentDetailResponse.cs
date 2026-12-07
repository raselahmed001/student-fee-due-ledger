namespace StudentFeeLedger.Application.Contracts;

/// <summary>Full student account, fee snapshot, and payment history.</summary>
public sealed record StudentDetailResponse(
    Guid Id,
    string Name,
    string Mobile,
    string ProgramName,
    string EnrolledBranchName,
    decimal DiscountPercent,
    IReadOnlyList<StudentCourseResponse> Courses,
    int TotalFee,
    int TotalDiscount,
    int TotalPayable,
    int TotalPaid,
    int Due,
    IReadOnlyList<PaymentResponse> Payments);
