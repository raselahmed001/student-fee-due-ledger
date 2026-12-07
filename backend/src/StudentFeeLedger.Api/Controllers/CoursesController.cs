using Microsoft.AspNetCore.Mvc;
using StudentFeeLedger.Application.Contracts;
using StudentFeeLedger.Application.Services;

namespace StudentFeeLedger.Api.Controllers;

/// <summary>Course fee maintenance endpoints.</summary>
[ApiController]
[Route("courses")]
[Produces("application/json")]
public sealed class CoursesController(ILedgerService ledger) : ControllerBase
{
    /// <summary>Updates the current fee for a course.</summary>
    [ProducesResponseType(typeof(CourseResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status422UnprocessableEntity)]
    [HttpPatch("{courseId:guid}")]
    public async Task<ActionResult<CourseResponse>> UpdateFee(
        Guid courseId,
        UpdateCourseRequest request,
        CancellationToken cancellationToken) =>
        Ok(await ledger.UpdateCourseFeeAsync(courseId, request, cancellationToken));
}
