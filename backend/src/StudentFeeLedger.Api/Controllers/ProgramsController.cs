using Microsoft.AspNetCore.Mvc;
using StudentFeeLedger.Application.Contracts;
using StudentFeeLedger.Application.Services;

namespace StudentFeeLedger.Api.Controllers;

[ApiController]
[Route("programs")]
[Produces("application/json")]
public sealed class ProgramsController(CatalogService catalog) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<ProgramResponse>>> Get(CancellationToken cancellationToken) =>
        Ok(await catalog.GetProgramsAsync(cancellationToken));

    [HttpPost]
    public async Task<ActionResult<ProgramResponse>> Create(
        CreateProgramRequest request,
        CancellationToken cancellationToken)
    {
        var program = await catalog.CreateProgramAsync(request, cancellationToken);
        return Created($"/programs/{program.Id}", program);
    }
}
