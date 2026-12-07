namespace StudentFeeLedger.Application.Abstractions;

public sealed record StudentBalance(
    Guid Id,
    string Name,
    string Mobile,
    Guid ProgramId,
    string ProgramName,
    int TotalPayable,
    int TotalPaid);
