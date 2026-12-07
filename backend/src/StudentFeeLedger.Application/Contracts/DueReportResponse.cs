namespace StudentFeeLedger.Application.Contracts;

/// <summary>Outstanding fees of the students enrolled at a branch, grouped by program.</summary>
public sealed record DueReportResponse(
    Guid BranchId,
    string BranchName,
    int StudentCount,
    long TotalPayable,
    long TotalPaid,
    long TotalDue,
    IReadOnlyList<ProgramDue> Programs);
