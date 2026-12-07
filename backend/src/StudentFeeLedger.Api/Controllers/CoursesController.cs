using Microsoft.AspNetCore.Mvc;
using StudentFeeLedger.Application.Contracts;
using StudentFeeLedger.Application.Services;

namespace StudentFeeLedger.Api.Controllers;

[ApiController]
[Route("courses")]
[Produces("application/json")]
public sealed class CoursesController(CatalogService catalog) : ControllerBase
{
    [HttpPatch("{courseId:guid}")]
    public async Task<ActionResult<CourseResponse>> UpdateFee(
        Guid courseId,
        UpdateCourseRequest request,
        CancellationToken cancellationToken) =>
        Ok(await catalog.UpdateCourseFeeAsync(courseId, request, cancellationToken));
}
