namespace StudentFeeLedger.Application.Contracts;

public sealed record StudentSummaryResponse(
    Guid Id,
    string Name,
    string Mobile,
    string ProgramName,
    int TotalPayable,
    int TotalPaid,
    int Due);
