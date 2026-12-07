using Microsoft.AspNetCore.Mvc;
using StudentFeeLedger.Application.Contracts;
using StudentFeeLedger.Application.Services;

namespace StudentFeeLedger.Api.Controllers;

/// <summary>Student enrollment, account, and payment endpoints.</summary>
[ApiController]
[Route("students")]
[Produces("application/json")]
public sealed class StudentsController(StudentService students, PaymentService payments) : ControllerBase
{
    /// <summary>Lists students, optionally filtered by name or mobile number.</summary>
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<StudentSummaryResponse>>> Get(
        [FromQuery] string? q,
        CancellationToken cancellationToken) =>
        Ok(await students.ListAsync(q, cancellationToken));

    /// <summary>Returns a student's fee account and payment history.</summary>
    [HttpGet("{studentId:guid}")]
    public async Task<ActionResult<StudentDetailResponse>> GetById(
        Guid studentId,
        CancellationToken cancellationToken) =>
        Ok(await students.GetAsync(studentId, cancellationToken));

    /// <summary>Enrolls a student in selected courses.</summary>
    [HttpPost]
    public async Task<ActionResult<EnrollStudentResponse>> Enroll(
        EnrollStudentRequest request,
        CancellationToken cancellationToken)
    {
        var student = await students.EnrollAsync(request, cancellationToken);
        return Created($"/students/{student.Id}", student);
    }

    /// <summary>Records a payment and creates its receipt.</summary>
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
