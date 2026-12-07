using StudentFeeLedger.Application.Contracts;

namespace StudentFeeLedger.Application.Services;

public interface ILedgerService
{
    Task<BranchResponse> CreateBranchAsync(CreateBranchRequest request, CancellationToken ct);
    Task<IReadOnlyList<BranchResponse>> GetBranchesAsync(CancellationToken ct);
    Task<ProgramResponse> CreateProgramAsync(CreateProgramRequest request, CancellationToken ct);
    Task<IReadOnlyList<ProgramResponse>> GetProgramsAsync(CancellationToken ct);
    Task<CourseResponse> UpdateCourseFeeAsync(Guid courseId, UpdateCourseRequest request, CancellationToken ct);
    Task<EnrollStudentResponse> EnrollStudentAsync(EnrollStudentRequest request, CancellationToken ct);
    Task<IReadOnlyList<StudentSummaryResponse>> ListStudentsAsync(string? query, CancellationToken ct);
    Task<StudentDetailResponse> GetStudentAsync(Guid studentId, CancellationToken ct);
    Task<PaymentResponse> CreatePaymentAsync(Guid studentId, CreatePaymentRequest request, CancellationToken ct);
    Task<PaymentReversalResponse> ReversePaymentAsync(Guid paymentId, ReversePaymentRequest request, CancellationToken ct);
    Task<CollectionResponse> GetCollectionAsync(Guid branchId, DateOnly date, CancellationToken ct);
    Task<DueReportResponse> GetDueReportAsync(Guid branchId, CancellationToken cancellationToken);
    Task<bool> CanConnectAsync(CancellationToken ct);
}
