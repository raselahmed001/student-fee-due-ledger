using Microsoft.AspNetCore.Mvc;
using StudentFeeLedger.Application.Contracts;
using StudentFeeLedger.Application.Services;

namespace StudentFeeLedger.Api.Controllers;

[ApiController]
[Route("students")]
[Produces("application/json")]
public sealed class StudentsController(StudentService students, PaymentService payments) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<StudentSummaryResponse>>> Get(
        [FromQuery] string? q,
        CancellationToken cancellationToken) =>
        Ok(await students.ListAsync(q, cancellationToken));

    [HttpGet("{studentId:guid}")]
    public async Task<ActionResult<StudentDetailResponse>> GetById(
        Guid studentId,
        CancellationToken cancellationToken) =>
        Ok(await students.GetAsync(studentId, cancellationToken));

    [HttpPost]
    public async Task<ActionResult<EnrollStudentResponse>> Enroll(
        EnrollStudentRequest request,
        CancellationToken cancellationToken)
    {
        var student = await students.EnrollAsync(request, cancellationToken);
        return Created($"/students/{student.Id}", student);
    }

    [HttpPost("{studentId:guid}/payments")]
    public async Task<ActionResult<PaymentResponse>> CreatePayment(
        Guid studentId,
        CreatePaymentRequest request,
        CancellationToken cancellationToken)
    {
        var payment = await payments.CreateAsync(studentId, request, cancellationToken);
        return Created($"/students/{studentId}", payment);
    }
}
