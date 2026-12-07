using Microsoft.AspNetCore.Mvc;
using StudentFeeLedger.Application.Contracts;
using StudentFeeLedger.Application.Services;

namespace StudentFeeLedger.Api.Controllers;

/// <summary>Program and course catalog endpoints.</summary>
[ApiController]
[Route("programs")]
[Produces("application/json")]
public sealed class ProgramsController(ILedgerService ledger) : ControllerBase
{
    /// <summary>Lists programs with their current course fees.</summary>
    [ProducesResponseType(typeof(IReadOnlyList<ProgramResponse>), StatusCodes.Status200OK)]
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<ProgramResponse>>> Get(CancellationToken cancellationToken) =>
        Ok(await ledger.GetProgramsAsync(cancellationToken));

    /// <summary>Creates a program with its initial courses.</summary>
    [ProducesResponseType(typeof(ProgramResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status422UnprocessableEntity)]
    [HttpPost]
    public async Task<ActionResult<ProgramResponse>> Create(
        CreateProgramRequest request,
        CancellationToken cancellationToken)
    {
        var program = await ledger.CreateProgramAsync(request, cancellationToken);
        return Created($"/programs/{program.Id}", program);
    }
}
