namespace StudentFeeLedger.Application.Contracts;

public sealed record DueReportResponse(
    Guid BranchId,
    string BranchName,
    int StudentCount,
    long TotalPayable,
    long TotalPaid,
    long TotalDue,
    IReadOnlyList<ProgramDue> Programs);
