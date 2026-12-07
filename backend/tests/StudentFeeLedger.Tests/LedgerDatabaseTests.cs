using StudentFeeLedger.Application.Contracts;
using StudentFeeLedger.Domain.Rules;

namespace StudentFeeLedger.Tests;

public sealed class LedgerDatabaseTests(LedgerDatabase database) : IClassFixture<LedgerDatabase>
{
    [PostgresFact]
    public async Task ParallelPayments_NeverExceedDue()
    {
        var (branch, program) = await database.CreateCatalog(fee: 1000);
        var student = await database.Enroll(branch, program);

        var statuses = await Task.WhenAll(Enumerable.Range(0, 40)
            .Select(_ => LedgerDatabase.StatusOf(database.Pay(student.Id, branch.Id, 100))));

        var account = await database.Run(x => x.Students.GetAsync(student.Id, default));
        Assert.Equal(10, statuses.Count(x => x == 200));
        Assert.Equal(30, statuses.Count(x => x == 422));
        Assert.Equal(0, account.Due);
    }

    [PostgresFact]
    public async Task ReceiptNumbers_HaveNoGapsOrDuplicates_WhenSomePaymentsFail()
    {
        var (branch, program) = await database.CreateCatalog(fee: 1000);
        var students = new List<EnrollStudentResponse>();
        for (var index = 0; index < 5; index++)
        {
            students.Add(await database.Enroll(branch, program));
        }

        // Every fourth payment is larger than the due and must not consume a number.
        await Task.WhenAll(Enumerable.Range(0, 60).Select(index => LedgerDatabase.StatusOf(
            database.Pay(students[index % 5].Id, branch.Id, index % 4 == 0 ? 5000 : 10))));

        var receipts = new List<string>();
        foreach (var student in students)
        {
            var account = await database.Run(x => x.Students.GetAsync(student.Id, default));
            receipts.AddRange(account.Payments.Select(x => x.ReceiptNumber));
        }

        Assert.Equal(
            Enumerable.Range(1, 45).Select(sequence => DomainRules.ReceiptNumber(branch.BranchCode, sequence)),
            receipts.Order());
    }

    [PostgresFact]
    public async Task ParallelReversals_SucceedOnlyOnce()
    {
        var (branch, program) = await database.CreateCatalog(fee: 1000);
        var student = await database.Enroll(branch, program);
        var payment = await database.Pay(student.Id, branch.Id, 400);

        var statuses = await Task.WhenAll(Enumerable.Range(0, 15).Select(_ => LedgerDatabase.StatusOf(
            database.Run(x => x.Payments.ReverseAsync(payment.Id, new ReversePaymentRequest("wrong"), default)))));

        var account = await database.Run(x => x.Students.GetAsync(student.Id, default));
        Assert.Equal(1, statuses.Count(x => x == 200));
        Assert.Equal(14, statuses.Count(x => x == 409));
        Assert.Equal(1000, account.Due);
    }

    [PostgresFact]
    public async Task Reversal_IsReportedOnItsOwnDay_AndEarlierReportDoesNotChange()
    {
        var (branch, program) = await database.CreateCatalog(fee: 1000);
        var student = await database.Enroll(branch, program);
        var receivedAt = DateTimeOffset.UtcNow.AddDays(-3);
        var payment = await database.Pay(student.Id, branch.Id, 400, receivedAt);
        var paymentDay = DomainRules.DhakaDate(receivedAt);

        await database.Run(x => x.Payments.ReverseAsync(payment.Id, new ReversePaymentRequest("wrong"), default));

        var before = await database.Run(x => x.Reports.GetCollectionAsync(branch.Id, paymentDay, default));
        var today = await database.Run(x => x.Reports.GetCollectionAsync(
            branch.Id, DomainRules.DhakaDate(DateTimeOffset.UtcNow), default));
        Assert.Equal(400, before.NetCollection);
        Assert.Equal(0, before.ReversalCount);
        Assert.Equal(-400, today.NetCollection);
    }

    [PostgresFact]
    public async Task FeeChange_DoesNotAlterExistingAccount()
    {
        var (branch, program) = await database.CreateCatalog(fee: 1000);
        var student = await database.Enroll(branch, program);

        await database.Run(x => x.Catalog.UpdateCourseFeeAsync(program.Courses[0].Id, new UpdateCourseRequest(9000), default));

        var account = await database.Run(x => x.Students.GetAsync(student.Id, default));
        Assert.Equal(1000, account.TotalPayable);
        Assert.Equal(1000, account.Due);
    }

    [PostgresFact]
    public async Task DueReport_GroupsStudentsOfTheEnrollmentBranchByProgram()
    {
        var (branch, program) = await database.CreateCatalog(fee: 1000);
        var (otherBranch, otherProgram) = await database.CreateCatalog(fee: 500);
        var first = await database.Enroll(branch, program);
        await database.Enroll(branch, program);
        await database.Enroll(branch, otherProgram);
        await database.Enroll(otherBranch, program);
        // Paid at another branch: it still reduces the enrollment branch's due.
        await database.Pay(first.Id, otherBranch.Id, 300);

        var report = await database.Run(x => x.Reports.GetDueReportAsync(branch.Id, default));

        Assert.Equal(3, report.StudentCount);
        Assert.Equal(2200, report.TotalDue);
        Assert.Equal([1700L, 500L], report.Programs.Select(x => x.TotalDue));
    }
}
