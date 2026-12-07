namespace StudentFeeLedger.Application.Contracts;

public sealed record ProgramDue(
    Guid ProgramId,
    string ProgramName,
    int StudentCount,
    long TotalPayable,
    long TotalPaid,
    long TotalDue);
