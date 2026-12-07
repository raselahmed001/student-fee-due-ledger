using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Logging;
using Npgsql;
using StudentFeeLedger.Application.Contracts;
using StudentFeeLedger.Application.Services;
using StudentFeeLedger.Domain.Entities;
using StudentFeeLedger.Domain.Rules;
using StudentFeeLedger.Infrastructure.Persistence;

namespace StudentFeeLedger.Infrastructure.Services;

public sealed class StudentFeeLedgerService(
    AppDbContext db,
    IDistributedCache cache,
    ILogger<StudentFeeLedgerService> logger) : ILedgerService
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    public async Task<BranchResponse> CreateBranchAsync(CreateBranchRequest request, CancellationToken ct)
    {
        var name = LedgerRequestValidator.ValidateBranch(request);
        var branch = new Branch { Id = Guid.NewGuid(), Name = name };
        db.Branches.Add(branch);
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

        await InvalidateAsync("branches");
        return new BranchResponse(branch.Id, branch.Name, branch.BranchCode);
    }

    public Task<IReadOnlyList<BranchResponse>> GetBranchesAsync(CancellationToken ct) =>
        GetCachedAsync<IReadOnlyList<BranchResponse>>("branches", async () =>
            await db.Branches.AsNoTracking().OrderBy(x => x.Name)
                .Select(x => new BranchResponse(x.Id, x.Name, x.BranchCode)).ToListAsync(ct), ct);

    public async Task<ProgramResponse> CreateProgramAsync(CreateProgramRequest request, CancellationToken ct)
    {
        var validated = LedgerRequestValidator.ValidateProgram(request);

        var courses = validated.Courses.Select(course => new Course
        {
            Id = Guid.NewGuid(),
            Name = course.Name,
            Fee = course.Fee!.Value
        }).ToList();

        var program = new TrainingProgram { Id = Guid.NewGuid(), Name = validated.Name, Courses = courses };
        db.Programs.Add(program);
        await db.SaveChangesAsync(ct);
        await InvalidateAsync("programs");
        return new ProgramResponse(program.Id, program.Name,
            courses.Select(x => new CourseResponse(x.Id, x.Name, x.Fee)).ToList());
    }

    public Task<IReadOnlyList<ProgramResponse>> GetProgramsAsync(CancellationToken ct) =>
        GetCachedAsync<IReadOnlyList<ProgramResponse>>("programs", async () =>
            await db.Programs.AsNoTracking().OrderBy(x => x.Name)
                .Select(x => new ProgramResponse(x.Id, x.Name,
                    x.Courses.OrderBy(course => course.Name)
                        .Select(course => new CourseResponse(course.Id, course.Name, course.Fee)).ToList()))
                .ToListAsync(ct), ct);

    public async Task<CourseResponse> UpdateCourseFeeAsync(
        Guid courseId,
        UpdateCourseRequest request,
        CancellationToken ct)
    {
        var fee = LedgerRequestValidator.ValidateCourseFee(request, $"fee-{courseId}");
        await using var transaction = await db.Database.BeginTransactionAsync(ct);
        var course = await db.Courses.FromSqlInterpolated(
                $"SELECT * FROM \"Courses\" WHERE \"Id\" = {courseId} FOR UPDATE")
            .SingleOrDefaultAsync(ct);
        if (course is null)
        {
            throw new LedgerException(404, "কোর্সটি পাওয়া যায়নি।");
        }

        course.Fee = fee;
        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);
        await InvalidateAsync("programs");
        return new CourseResponse(course.Id, course.Name, course.Fee);
    }

    public async Task<EnrollStudentResponse> EnrollStudentAsync(EnrollStudentRequest request, CancellationToken ct)
    {
        request = LedgerRequestValidator.ValidateEnrollment(request);

        await using var transaction = await db.Database.BeginTransactionAsync(ct);
        if (!await db.Branches.AnyAsync(x => x.Id == request.BranchId, ct))
        {
            throw new LedgerException(422, "নির্বাচিত শাখাটি পাওয়া যায়নি।", "branchId");
        }

        if (!await db.Programs.AnyAsync(x => x.Id == request.ProgramId, ct))
        {
            throw new LedgerException(422, "নির্বাচিত প্রশিক্ষণ কর্মসূচিটি পাওয়া যায়নি।", "programId");
        }

        var ids = request.CourseIds.ToArray();
        var courses = await db.Courses.FromSqlInterpolated(
                $"SELECT * FROM \"Courses\" WHERE \"Id\" = ANY({ids}) ORDER BY \"Id\" FOR SHARE")
            .ToListAsync(ct);
        if (courses.Count != ids.Length || courses.Any(x => x.ProgramId != request.ProgramId))
        {
            throw new LedgerException(422, "নির্বাচিত সব কোর্স এই প্রশিক্ষণ কর্মসূচির হতে হবে।", "courseIds");
        }

        int totalFee;
        try
        {
            totalFee = checked(courses.Sum(x => x.Fee));
        }
        catch (OverflowException)
        {
            throw new LedgerException(422, "কোর্সগুলোর মোট ফি গ্রহণযোগ্য সীমা ছাড়িয়েছে।", "courseIds");
        }

        var totalDiscount = DomainRules.CalculateDiscount(totalFee, request.DiscountPercent);
        var discounts = DomainRules.AllocateDiscount(courses.Select(x => x.Fee).ToArray(), totalDiscount);
        var student = new Student
        {
            Id = Guid.NewGuid(),
            BranchId = request.BranchId,
            ProgramId = request.ProgramId,
            Name = request.Name,
            Mobile = request.Mobile,
            DiscountPercent = request.DiscountPercent,
            TotalFee = totalFee,
            TotalDiscount = totalDiscount,
            TotalPayable = totalFee - totalDiscount,
            EnrolledAt = DateTimeOffset.UtcNow,
            Courses = courses.Select((course, index) => new StudentCourse
            {
                Id = Guid.NewGuid(),
                CourseName = course.Name,
                Fee = course.Fee,
                Discount = discounts[index],
                Payable = course.Fee - discounts[index]
            }).ToList()
        };

        db.Students.Add(student);
        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);

        return new EnrollStudentResponse(
            student.Id,
            student.Name,
            student.Mobile,
            student.TotalFee,
            student.TotalDiscount,
            student.TotalPayable,
            student.Courses.Select(x => new StudentCourseResponse(x.CourseName, x.Fee, x.Discount, x.Payable)).ToList());
    }

    public async Task<IReadOnlyList<StudentSummaryResponse>> ListStudentsAsync(string? query, CancellationToken ct)
    {
        var students =
            from student in db.Students.AsNoTracking()
            join program in db.Programs.AsNoTracking() on student.ProgramId equals program.Id
            select new { Student = student, ProgramName = program.Name };

        if (!string.IsNullOrWhiteSpace(query))
        {
            var search = query.Trim();
            students = students.Where(x => EF.Functions.ILike(x.Student.Name, $"%{search}%") ||
                                           EF.Functions.ILike(x.Student.Mobile, $"%{search}%"));
        }

        var rows = await students
            .OrderBy(x => x.Student.Name)
            .Select(x => new
            {
                x.Student.Id,
                x.Student.Name,
                x.Student.Mobile,
                x.ProgramName,
                x.Student.TotalPayable,
                TotalPaid = db.Payments
                    .Where(payment => payment.StudentId == x.Student.Id &&
                                      !db.Reversals.Any(reversal => reversal.PaymentId == payment.Id))
                    .Sum(payment => (int?)payment.Amount) ?? 0
            })
            .ToListAsync(ct);

        return rows.Select(x => new StudentSummaryResponse(
            x.Id, x.Name, x.Mobile, x.ProgramName, x.TotalPayable, x.TotalPaid, x.TotalPayable - x.TotalPaid)).ToList();
    }

    public async Task<StudentDetailResponse> GetStudentAsync(Guid studentId, CancellationToken ct)
    {
        var student = await db.Students.AsNoTracking()
            .Include(x => x.Courses)
            .SingleOrDefaultAsync(x => x.Id == studentId, ct);
        if (student is null)
        {
            throw new LedgerException(404, "শিক্ষার্থীকে পাওয়া যায়নি।");
        }

        var programName = await db.Programs.Where(x => x.Id == student.ProgramId)
            .Select(x => x.Name).SingleAsync(ct);
        var branchNames = await db.Branches.AsNoTracking().ToDictionaryAsync(x => x.Id, x => x.Name, ct);
        var payments = await db.Payments.AsNoTracking()
            .Where(x => x.StudentId == studentId)
            .Include(x => x.Reversal)
            .OrderByDescending(x => x.ReceivedAt)
            .ToListAsync(ct);
        var totalPaid = payments.Where(x => x.Reversal is null).Sum(x => x.Amount);

        return new StudentDetailResponse(
            student.Id,
            student.Name,
            student.Mobile,
            programName,
            branchNames[student.BranchId],
            student.DiscountPercent,
            student.Courses.OrderBy(x => x.CourseName)
                .Select(x => new StudentCourseResponse(x.CourseName, x.Fee, x.Discount, x.Payable)).ToList(),
            student.TotalFee,
            student.TotalDiscount,
            student.TotalPayable,
            totalPaid,
            student.TotalPayable - totalPaid,
            payments.Select(x => new PaymentResponse(
                x.Id,
                x.BranchId,
                branchNames[x.BranchId],
                x.Amount,
                x.ReceiptNumber,
                x.ReceivedAt,
                x.Reversal?.Reason,
                x.Reversal?.ReversedAt)).ToList());
    }

    public async Task<PaymentResponse> CreatePaymentAsync(
        Guid studentId,
        CreatePaymentRequest request,
        CancellationToken ct)
    {
        var receivedAt = LedgerRequestValidator.ValidatePayment(request, DateTimeOffset.UtcNow);

        await using var transaction = await db.Database.BeginTransactionAsync(ct);
        var student = await LockStudentAsync(studentId, ct);
        if (student is null)
        {
            throw new LedgerException(404, "শিক্ষার্থীকে পাওয়া যায়নি।");
        }

        var paid = await ActivePaymentsForStudent(studentId).SumAsync(x => (int?)x.Amount, ct) ?? 0;
        var due = student.TotalPayable - paid;
        if (request.Amount > due)
        {
            throw new LedgerException(422, $"জমার অঙ্ক বকেয়া {due:N0} টাকার বেশি হতে পারবে না।", "amount");
        }

        var branch = await db.Branches.FromSqlInterpolated(
                $"SELECT * FROM \"Branches\" WHERE \"Id\" = {request.BranchId} FOR UPDATE")
            .SingleOrDefaultAsync(ct);
        if (branch is null)
        {
            throw new LedgerException(422, "নির্বাচিত আদায়কারী শাখাটি পাওয়া যায়নি।", "branchId");
        }

        string receipt;
        try
        {
            receipt = DomainRules.ReceiptNumber(branch.BranchCode, branch.NextReceiptSequence);
        }
        catch (DomainException exception)
        {
            throw new LedgerException(422, exception.Message);
        }

        branch.NextReceiptSequence++;
        var payment = new Payment
        {
            Id = Guid.NewGuid(),
            StudentId = studentId,
            BranchId = branch.Id,
            Amount = request.Amount,
            ReceiptNumber = receipt,
            ReceivedAt = receivedAt
        };
        db.Payments.Add(payment);
        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);

        return new PaymentResponse(
            payment.Id, branch.Id, branch.Name, payment.Amount, payment.ReceiptNumber, payment.ReceivedAt, null, null);
    }

    public async Task<PaymentReversalResponse> ReversePaymentAsync(
        Guid paymentId,
        ReversePaymentRequest request,
        CancellationToken ct)
    {
        var reason = LedgerRequestValidator.ValidateReversal(request);
        var paymentLookup = await db.Payments.AsNoTracking()
            .Where(x => x.Id == paymentId)
            .Select(x => new { x.StudentId })
            .SingleOrDefaultAsync(ct);
        if (paymentLookup is null)
        {
            throw new LedgerException(404, "জমার তথ্যটি পাওয়া যায়নি।");
        }

        await using var transaction = await db.Database.BeginTransactionAsync(ct);
        if (await LockStudentAsync(paymentLookup.StudentId, ct) is null)
        {
            throw new LedgerException(404, "শিক্ষার্থীকে পাওয়া যায়নি।");
        }

        var payment = await db.Payments.SingleOrDefaultAsync(x => x.Id == paymentId, ct);
        if (payment is null)
        {
            throw new LedgerException(404, "জমার তথ্যটি পাওয়া যায়নি।");
        }

        if (await db.Reversals.AnyAsync(x => x.PaymentId == paymentId, ct))
        {
            throw new LedgerException(409, "এই জমাটি আগেই বাতিল করা হয়েছে।");
        }

        db.Reversals.Add(new Reversal
        {
            Id = Guid.NewGuid(),
            PaymentId = paymentId,
            Reason = reason,
            ReversedAt = DateTimeOffset.UtcNow
        });
        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);

        return new PaymentReversalResponse(payment.Id, true);
    }

    public async Task<CollectionResponse> GetCollectionAsync(Guid branchId, DateOnly date, CancellationToken ct)
    {
        var branch = await db.Branches.AsNoTracking().SingleOrDefaultAsync(x => x.Id == branchId, ct);
        if (branch is null)
        {
            throw new LedgerException(404, "শাখাটি পাওয়া যায়নি।");
        }

        var (start, end) = DomainRules.DhakaDayUtc(date);
        var payments = await (
            from payment in db.Payments.AsNoTracking()
            join student in db.Students.AsNoTracking() on payment.StudentId equals student.Id
            where payment.BranchId == branchId && payment.ReceivedAt >= start && payment.ReceivedAt < end
            select new CollectionEntry(
                "payment", payment.ReceiptNumber, payment.Id, student.Id, student.Name,
                payment.Amount, payment.ReceivedAt, null))
            .ToListAsync(ct);

        var reversals = await (
            from reversal in db.Reversals.AsNoTracking()
            join payment in db.Payments.AsNoTracking() on reversal.PaymentId equals payment.Id
            join student in db.Students.AsNoTracking() on payment.StudentId equals student.Id
            where payment.BranchId == branchId && reversal.ReversedAt >= start && reversal.ReversedAt < end
            select new CollectionEntry(
                "reversal", payment.ReceiptNumber, payment.Id, student.Id, student.Name,
                payment.Amount, reversal.ReversedAt, reversal.Reason))
            .ToListAsync(ct);

        var entries = payments.Concat(reversals).OrderBy(x => x.OccurredAt).ToList();
        var received = payments.Sum(x => x.Amount);
        var reversed = reversals.Sum(x => x.Amount);
        return new CollectionResponse(
            branch.Id,
            branch.Name,
            date,
            payments.Count,
            received,
            reversals.Count,
            reversed,
            received - reversed,
            entries);
    }

    public async Task<DueReportResponse> GetDueReportAsync(Guid branchId, CancellationToken ct)
    {
        var branch = await db.Branches.AsNoTracking().SingleOrDefaultAsync(x => x.Id == branchId, ct);
        if (branch is null)
        {
            throw new LedgerException(404, "শাখাটি পাওয়া যায়নি।");
        }

        // One query, so payable and paid come from the same database snapshot.
        var students = await (
            from student in db.Students.AsNoTracking()
            join program in db.Programs.AsNoTracking() on student.ProgramId equals program.Id
            where student.BranchId == branchId
            select new
            {
                student.ProgramId,
                ProgramName = program.Name,
                student.TotalPayable,
                Paid = db.Payments
                    .Where(payment => payment.StudentId == student.Id &&
                                      !db.Reversals.Any(reversal => reversal.PaymentId == payment.Id))
                    .Sum(payment => (int?)payment.Amount) ?? 0
            })
            .ToListAsync(ct);

        var programs = students
            .GroupBy(x => new { x.ProgramId, x.ProgramName })
            .Select(group =>
            {
                var payable = group.Sum(x => (long)x.TotalPayable);
                var paid = group.Sum(x => (long)x.Paid);
                return new ProgramDue(
                    group.Key.ProgramId, group.Key.ProgramName, group.Count(), payable, paid, payable - paid);
            })
            .OrderByDescending(x => x.TotalDue)
            .ThenBy(x => x.ProgramName)
            .ToList();

        return new DueReportResponse(
            branch.Id,
            branch.Name,
            students.Count,
            programs.Sum(x => x.TotalPayable),
            programs.Sum(x => x.TotalPaid),
            programs.Sum(x => x.TotalDue),
            programs);
    }

    public Task<bool> CanConnectAsync(CancellationToken ct) => db.Database.CanConnectAsync(ct);

    private IQueryable<Payment> ActivePaymentsForStudent(Guid studentId) =>
        db.Payments.Where(payment => payment.StudentId == studentId &&
                                    !db.Reversals.Any(reversal => reversal.PaymentId == payment.Id));

    private Task<Student?> LockStudentAsync(Guid studentId, CancellationToken ct) =>
        db.Students.FromSqlInterpolated(
                $"SELECT * FROM \"Students\" WHERE \"Id\" = {studentId} FOR UPDATE")
            .SingleOrDefaultAsync(ct);

    private async Task<T> GetCachedAsync<T>(string key, Func<Task<T>> factory, CancellationToken ct)
    {
        try
        {
            var cached = await cache.GetStringAsync(key, ct);
            if (cached is not null && JsonSerializer.Deserialize<T>(cached, JsonOptions) is { } hit)
            {
                return hit;
            }
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            logger.LogWarning(exception, "Cache read failed for {Key}; using the database.", key);
            return await factory();
        }

        var value = await factory();
        try
        {
            await cache.SetStringAsync(key, JsonSerializer.Serialize(value, JsonOptions),
                new DistributedCacheEntryOptions { AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(2) }, ct);
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            logger.LogWarning(exception, "Cache write failed for {Key}.", key);
        }

        return value;
    }

    // Runs after the database commit, so a cache failure must not turn a saved change into an error.
    private async Task InvalidateAsync(string key)
    {
        try
        {
            await cache.RemoveAsync(key, CancellationToken.None);
        }
        catch (Exception exception)
        {
            logger.LogWarning(exception, "Cache invalidation failed for {Key}.", key);
        }
    }
}
