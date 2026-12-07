using StudentFeeLedger.Application.Contracts;
using StudentFeeLedger.Domain.Entities;

namespace StudentFeeLedger.Application.Abstractions;

/// <summary>
/// The persistence the use cases need. "Lock" methods hold the row until the current transaction ends,
/// across all application instances.
/// </summary>
public interface ILedgerStore
{
    Task<ILedgerTransaction> BeginTransactionAsync(CancellationToken ct);
    void Add<TEntity>(TEntity entity) where TEntity : class;
    Task SaveChangesAsync(CancellationToken ct);
    Task<bool> CanConnectAsync(CancellationToken ct);

    Task<IReadOnlyList<Branch>> GetBranchesAsync(CancellationToken ct);
    Task<Branch?> FindBranchAsync(Guid id, CancellationToken ct);
    Task<Branch?> LockBranchAsync(Guid id, CancellationToken ct);

    Task<IReadOnlyList<TrainingProgram>> GetProgramsAsync(CancellationToken ct);
    Task<TrainingProgram?> FindProgramAsync(Guid id, CancellationToken ct);
    Task<Course?> LockCourseAsync(Guid id, CancellationToken ct);

    /// <summary>Blocks fee changes to these courses, but not other readers.</summary>
    Task<IReadOnlyList<Course>> LockCoursesForReadAsync(Guid[] ids, CancellationToken ct);

    Task<Student?> FindStudentWithCoursesAsync(Guid id, CancellationToken ct);
    Task<Student?> LockStudentAsync(Guid id, CancellationToken ct);

    /// <summary>Students with the sum of their payments that are not reversed.</summary>
    Task<IReadOnlyList<StudentBalance>> GetStudentBalancesAsync(string? search, Guid? branchId, CancellationToken ct);
    Task<int> GetPaidAmountAsync(Guid studentId, CancellationToken ct);

    Task<Payment?> FindPaymentAsync(Guid id, CancellationToken ct);
    Task<IReadOnlyList<Payment>> GetPaymentsWithReversalsAsync(Guid studentId, CancellationToken ct);
    Task<bool> IsReversedAsync(Guid paymentId, CancellationToken ct);

    Task<IReadOnlyList<CollectionEntry>> GetPaymentEntriesAsync(
        Guid branchId, DateTimeOffset start, DateTimeOffset end, CancellationToken ct);
    Task<IReadOnlyList<CollectionEntry>> GetReversalEntriesAsync(
        Guid branchId, DateTimeOffset start, DateTimeOffset end, CancellationToken ct);
}
