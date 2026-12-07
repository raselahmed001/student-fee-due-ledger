using Microsoft.AspNetCore.Mvc;
using StudentFeeLedger.Application.Abstractions;

namespace StudentFeeLedger.Api.Controllers;

/// <summary>Application health endpoint.</summary>
[ApiController]
[Route("health")]
[Produces("application/json")]
public sealed class HealthController(ILedgerStore store) : ControllerBase
{
    /// <summary>Checks database connectivity.</summary>
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status503ServiceUnavailable)]
    [HttpGet]
    public async Task<IActionResult> Get(CancellationToken cancellationToken) =>
        await store.CanConnectAsync(cancellationToken)
            ? Ok(new { status = "ok" })
            : StatusCode(StatusCodes.Status503ServiceUnavailable);
}
