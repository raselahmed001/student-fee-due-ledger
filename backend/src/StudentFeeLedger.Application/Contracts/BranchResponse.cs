namespace StudentFeeLedger.Application.Contracts;

/// <summary>Branch details returned by the API.</summary>
public sealed record BranchResponse(Guid Id, string Name, int BranchCode);
