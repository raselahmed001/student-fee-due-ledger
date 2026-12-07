using Microsoft.AspNetCore.Mvc;
using StudentFeeLedger.Application.Contracts;
using StudentFeeLedger.Application.Services;

namespace StudentFeeLedger.Api.Controllers;

[ApiController]
[Route("branches")]
[Produces("application/json")]
public sealed class BranchesController(CatalogService catalog, ReportService reports) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<BranchResponse>>> Get(CancellationToken cancellationToken) =>
        Ok(await catalog.GetBranchesAsync(cancellationToken));

    [HttpPost]
    public async Task<ActionResult<BranchResponse>> Create(
        CreateBranchRequest request,
        CancellationToken cancellationToken)
    {
        var branch = await catalog.CreateBranchAsync(request, cancellationToken);
        return Created($"/branches/{branch.Id}", branch);
    }

    [HttpGet("{branchId:guid}/due-report")]
    public async Task<ActionResult<DueReportResponse>> GetDueReport(
        Guid branchId,
        CancellationToken cancellationToken) =>
        Ok(await reports.GetDueReportAsync(branchId, cancellationToken));

    [HttpGet("{branchId:guid}/collections")]
    public async Task<ActionResult<CollectionResponse>> GetCollection(
        Guid branchId,
        [FromQuery] DateOnly? date,
        CancellationToken cancellationToken) =>
        Ok(await reports.GetCollectionAsync(
            branchId, LedgerRequestValidator.ValidateReportDate(date), cancellationToken));
}
