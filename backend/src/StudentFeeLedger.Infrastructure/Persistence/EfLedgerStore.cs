using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using Npgsql;
using StudentFeeLedger.Application.Abstractions;
using StudentFeeLedger.Application.Contracts;
using StudentFeeLedger.Application.Services;
using StudentFeeLedger.Domain.Entities;

namespace StudentFeeLedger.Infrastructure.Persistence;

/// <summary>EF Core and PostgreSQL implementation of <see cref="ILedgerStore"/>.</summary>
public sealed class EfLedgerStore(AppDbContext db) : ILedgerStore
{
    public async Task<ILedgerTransaction> BeginTransactionAsync(CancellationToken ct) =>
        new Transaction(await db.Database.BeginTransactionAsync(ct));

    public void Add<TEntity>(TEntity entity) where TEntity : class => db.Add(entity);

    public async Task SaveChangesAsync(CancellationToken ct)
    {
        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateException exception) when (
            exception.InnerException is PostgresException
            {
                SqlState: PostgresErrorCodes.CheckViolation,
                ConstraintName: "CK_Branches_BranchCode"
            })
        {
            throw new LedgerException(422, "সর্বোচ্চ ৯৯টি শাখার রসিদ-সংকেত বরাদ্দ করা সম্ভব।");
        }
    }

    public Task<bool> CanConnectAsync(CancellationToken ct) => db.Database.CanConnectAsync(ct);

    public async Task<IReadOnlyList<Branch>> GetBranchesAsync(CancellationToken ct) =>
        await db.Branches.AsNoTracking().OrderBy(x => x.Name).ToListAsync(ct);

    public Task<Branch?> FindBranchAsync(Guid id, CancellationToken ct) =>
        db.Branches.AsNoTracking().SingleOrDefaultAsync(x => x.Id == id, ct);

    public Task<Branch?> LockBranchAsync(Guid id, CancellationToken ct) =>
        db.Branches.FromSqlInterpolated($"SELECT * FROM \"Branches\" WHERE \"Id\" = {id} FOR UPDATE")
            .SingleOrDefaultAsync(ct);

    public async Task<IReadOnlyList<TrainingProgram>> GetProgramsAsync(CancellationToken ct) =>
        await db.Programs.AsNoTracking()
            .Include(x => x.Courses.OrderBy(course => course.Name))
            .OrderBy(x => x.Name)
            .ToListAsync(ct);

    public Task<TrainingProgram?> FindProgramAsync(Guid id, CancellationToken ct) =>
        db.Programs.AsNoTracking().SingleOrDefaultAsync(x => x.Id == id, ct);

    public Task<Course?> LockCourseAsync(Guid id, CancellationToken ct) =>
        db.Courses.FromSqlInterpolated($"SELECT * FROM \"Courses\" WHERE \"Id\" = {id} FOR UPDATE")
            .SingleOrDefaultAsync(ct);

    public async Task<IReadOnlyList<Course>> LockCoursesForReadAsync(Guid[] ids, CancellationToken ct) =>
        await db.Courses.FromSqlInterpolated(
                $"SELECT * FROM \"Courses\" WHERE \"Id\" = ANY({ids}) ORDER BY \"Id\" FOR SHARE")
            .ToListAsync(ct);

    public Task<Student?> FindStudentWithCoursesAsync(Guid id, CancellationToken ct) =>
        db.Students.AsNoTracking().Include(x => x.Courses).SingleOrDefaultAsync(x => x.Id == id, ct);

    public Task<Student?> LockStudentAsync(Guid id, CancellationToken ct) =>
        db.Students.FromSqlInterpolated($"SELECT * FROM \"Students\" WHERE \"Id\" = {id} FOR UPDATE")
            .SingleOrDefaultAsync(ct);

    public async Task<IReadOnlyList<StudentBalance>> GetStudentBalancesAsync(
        string? search,
        Guid? branchId,
        CancellationToken ct)
    {
        var students = db.Students.AsNoTracking();
        if (branchId is not null)
        {
            students = students.Where(x => x.BranchId == branchId);
        }

        if (!string.IsNullOrWhiteSpace(search))
        {
            var pattern = $"%{search.Trim()}%";
            students = students.Where(x => EF.Functions.ILike(x.Name, pattern) ||
                                           EF.Functions.ILike(x.Mobile, pattern));
        }

        // One query, so payable and paid come from the same database snapshot.
        var query =
            from student in students
            join program in db.Programs.AsNoTracking() on student.ProgramId equals program.Id
            orderby student.Name
            select new StudentBalance(
                student.Id,
                student.Name,
                student.Mobile,
                student.ProgramId,
                program.Name,
                student.TotalPayable,
                db.Payments
                    .Where(payment => payment.StudentId == student.Id &&
                                      !db.Reversals.Any(reversal => reversal.PaymentId == payment.Id))
                    .Sum(payment => (int?)payment.Amount) ?? 0);

        return await query.ToListAsync(ct);
    }

    public async Task<int> GetPaidAmountAsync(Guid studentId, CancellationToken ct) =>
        await db.Payments
            .Where(payment => payment.StudentId == studentId &&
                              !db.Reversals.Any(reversal => reversal.PaymentId == payment.Id))
            .SumAsync(x => (int?)x.Amount, ct) ?? 0;

    public Task<Payment?> FindPaymentAsync(Guid id, CancellationToken ct) =>
        db.Payments.AsNoTracking().SingleOrDefaultAsync(x => x.Id == id, ct);

    public async Task<IReadOnlyList<Payment>> GetPaymentsWithReversalsAsync(Guid studentId, CancellationToken ct) =>
        await db.Payments.AsNoTracking()
            .Where(x => x.StudentId == studentId)
            .Include(x => x.Reversal)
            .OrderByDescending(x => x.ReceivedAt)
            .ToListAsync(ct);

    public Task<bool> IsReversedAsync(Guid paymentId, CancellationToken ct) =>
        db.Reversals.AnyAsync(x => x.PaymentId == paymentId, ct);

    public async Task<IReadOnlyList<CollectionEntry>> GetPaymentEntriesAsync(
        Guid branchId,
        DateTimeOffset start,
        DateTimeOffset end,
        CancellationToken ct) =>
        await (
            from payment in db.Payments.AsNoTracking()
            join student in db.Students.AsNoTracking() on payment.StudentId equals student.Id
            where payment.BranchId == branchId && payment.ReceivedAt >= start && payment.ReceivedAt < end
            select new CollectionEntry(
                "payment", payment.ReceiptNumber, payment.Id, student.Id, student.Name,
                payment.Amount, payment.ReceivedAt, null))
            .ToListAsync(ct);

    public async Task<IReadOnlyList<CollectionEntry>> GetReversalEntriesAsync(
        Guid branchId,
        DateTimeOffset start,
        DateTimeOffset end,
        CancellationToken ct) =>
        await (
            from reversal in db.Reversals.AsNoTracking()
            join payment in db.Payments.AsNoTracking() on reversal.PaymentId equals payment.Id
            join student in db.Students.AsNoTracking() on payment.StudentId equals student.Id
            where payment.BranchId == branchId && reversal.ReversedAt >= start && reversal.ReversedAt < end
            select new CollectionEntry(
                "reversal", payment.ReceiptNumber, payment.Id, student.Id, student.Name,
                payment.Amount, reversal.ReversedAt, reversal.Reason))
            .ToListAsync(ct);

    private sealed class Transaction(IDbContextTransaction transaction) : ILedgerTransaction
    {
        public Task CommitAsync(CancellationToken ct) => transaction.CommitAsync(ct);

        public ValueTask DisposeAsync() => transaction.DisposeAsync();
    }
}
