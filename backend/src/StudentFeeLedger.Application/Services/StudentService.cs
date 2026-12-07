using StudentFeeLedger.Application.Abstractions;
using StudentFeeLedger.Application.Contracts;
using StudentFeeLedger.Domain.Entities;
using StudentFeeLedger.Domain.Rules;

namespace StudentFeeLedger.Application.Services;

/// <summary>Enrollment and student accounts.</summary>
public sealed class StudentService(ILedgerStore store)
{
    public async Task<EnrollStudentResponse> EnrollAsync(EnrollStudentRequest request, CancellationToken ct)
    {
        request = LedgerRequestValidator.ValidateEnrollment(request);

        await using var transaction = await store.BeginTransactionAsync(ct);
        if (await store.FindBranchAsync(request.BranchId, ct) is null)
        {
            throw new LedgerException(422, "নির্বাচিত শাখাটি পাওয়া যায়নি।", "branchId");
        }

        if (await store.FindProgramAsync(request.ProgramId, ct) is null)
        {
            throw new LedgerException(422, "নির্বাচিত প্রশিক্ষণ কর্মসূচিটি পাওয়া যায়নি।", "programId");
        }

        var ids = request.CourseIds.ToArray();
        var courses = await store.LockCoursesForReadAsync(ids, ct);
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

        store.Add(student);
        await store.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);

        return new EnrollStudentResponse(
            student.Id,
            student.Name,
            student.Mobile,
            student.TotalFee,
            student.TotalDiscount,
            student.TotalPayable,
            student.Courses.Select(ToResponse).ToList());
    }

    public async Task<IReadOnlyList<StudentSummaryResponse>> ListAsync(string? search, CancellationToken ct) =>
        (await store.GetStudentBalancesAsync(search, branchId: null, ct))
            .Select(x => new StudentSummaryResponse(
                x.Id, x.Name, x.Mobile, x.ProgramName, x.TotalPayable, x.TotalPaid, x.TotalPayable - x.TotalPaid))
            .ToList();

    public async Task<StudentDetailResponse> GetAsync(Guid studentId, CancellationToken ct)
    {
        var student = await store.FindStudentWithCoursesAsync(studentId, ct)
            ?? throw new LedgerException(404, "শিক্ষার্থীকে পাওয়া যায়নি।");
        var program = (await store.FindProgramAsync(student.ProgramId, ct))!;
        var branchNames = (await store.GetBranchesAsync(ct)).ToDictionary(x => x.Id, x => x.Name);
        var payments = await store.GetPaymentsWithReversalsAsync(studentId, ct);
        var totalPaid = payments.Where(x => x.Reversal is null).Sum(x => x.Amount);

        return new StudentDetailResponse(
            student.Id,
            student.Name,
            student.Mobile,
            program.Name,
            branchNames[student.BranchId],
            student.DiscountPercent,
            student.Courses.OrderBy(x => x.CourseName).Select(ToResponse).ToList(),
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

    private static StudentCourseResponse ToResponse(StudentCourse course) =>
        new(course.CourseName, course.Fee, course.Discount, course.Payable);
}
