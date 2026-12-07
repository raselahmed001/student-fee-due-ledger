using Microsoft.AspNetCore.Mvc;
using StudentFeeLedger.Application.Contracts;
using StudentFeeLedger.Application.Services;

namespace StudentFeeLedger.Api.Controllers;

/// <summary>Branch setup and daily collection report endpoints.</summary>
[ApiController]
[Route("branches")]
[Produces("application/json")]
public sealed class BranchesController(CatalogService catalog, ReportService reports) : ControllerBase
{
    /// <summary>Lists all configured branches.</summary>
    [ProducesResponseType(typeof(IReadOnlyList<BranchResponse>), StatusCodes.Status200OK)]
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<BranchResponse>>> Get(CancellationToken cancellationToken) =>
        Ok(await catalog.GetBranchesAsync(cancellationToken));

    /// <summary>Creates a branch and assigns its receipt prefix.</summary>
    [ProducesResponseType(typeof(BranchResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status422UnprocessableEntity)]
    [HttpPost]
    public async Task<ActionResult<BranchResponse>> Create(
        CreateBranchRequest request,
        CancellationToken cancellationToken)
    {
        var branch = await catalog.CreateBranchAsync(request, cancellationToken);
        return Created($"/branches/{branch.Id}", branch);
    }

    /// <summary>Returns the outstanding fees of students enrolled at a branch, by program.</summary>
    [ProducesResponseType(typeof(DueReportResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [HttpGet("{branchId:guid}/due-report")]
    public async Task<ActionResult<DueReportResponse>> GetDueReport(
        Guid branchId,
        CancellationToken cancellationToken) =>
        Ok(await reports.GetDueReportAsync(branchId, cancellationToken));

    /// <summary>Returns payment and reversal totals for a branch and date.</summary>
    [ProducesResponseType(typeof(CollectionResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status422UnprocessableEntity)]
    [HttpGet("{branchId:guid}/collections")]
    public async Task<ActionResult<CollectionResponse>> GetCollection(
        Guid branchId,
        [FromQuery] DateOnly? date,
        CancellationToken cancellationToken) =>
        Ok(await reports.GetCollectionAsync(
            branchId, LedgerRequestValidator.ValidateReportDate(date), cancellationToken));
}
