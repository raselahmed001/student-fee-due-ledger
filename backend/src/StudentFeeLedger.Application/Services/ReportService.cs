using StudentFeeLedger.Application.Abstractions;
using StudentFeeLedger.Application.Contracts;
using StudentFeeLedger.Domain.Entities;
using StudentFeeLedger.Domain.Rules;

namespace StudentFeeLedger.Application.Services;

/// <summary>Daily collection and due reports of a branch.</summary>
public sealed class ReportService(ILedgerStore store)
{
    public async Task<CollectionResponse> GetCollectionAsync(Guid branchId, DateOnly date, CancellationToken ct)
    {
        var branch = await FindBranchAsync(branchId, ct);
        var (start, end) = DomainRules.DhakaDayUtc(date);
        var payments = await store.GetPaymentEntriesAsync(branchId, start, end, ct);
        var reversals = await store.GetReversalEntriesAsync(branchId, start, end, ct);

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
            payments.Concat(reversals).OrderBy(x => x.OccurredAt).ToList());
    }

    public async Task<DueReportResponse> GetDueReportAsync(Guid branchId, CancellationToken ct)
    {
        var branch = await FindBranchAsync(branchId, ct);
        var students = await store.GetStudentBalancesAsync(search: null, branchId, ct);

        var programs = students
            .GroupBy(x => new { x.ProgramId, x.ProgramName })
            .Select(group =>
            {
                var payable = group.Sum(x => (long)x.TotalPayable);
                var paid = group.Sum(x => (long)x.TotalPaid);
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

    private async Task<Branch> FindBranchAsync(Guid branchId, CancellationToken ct) =>
        await store.FindBranchAsync(branchId, ct)
        ?? throw new LedgerException(404, "শাখাটি পাওয়া যায়নি।");
}
