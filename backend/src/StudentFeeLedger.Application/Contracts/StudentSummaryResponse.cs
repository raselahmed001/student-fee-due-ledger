namespace StudentFeeLedger.Application.Contracts;

/// <summary>Student account totals used in the ledger list.</summary>
public sealed record StudentSummaryResponse(
    Guid Id,
    string Name,
    string Mobile,
    string ProgramName,
    int TotalPayable,
    int TotalPaid,
    int Due);
