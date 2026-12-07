using Microsoft.AspNetCore.Mvc;
using StudentFeeLedger.Application.Contracts;
using StudentFeeLedger.Application.Services;

namespace StudentFeeLedger.Api.Controllers;

/// <summary>Payment reversal endpoints.</summary>
[ApiController]
[Route("payments")]
[Produces("application/json")]
public sealed class PaymentsController(PaymentService payments) : ControllerBase
{
    /// <summary>Appends an auditable reversal for a payment.</summary>
    [ProducesResponseType(typeof(PaymentReversalResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    [HttpPost("{paymentId:guid}/reversal")]
    public async Task<ActionResult<PaymentReversalResponse>> Reverse(
        Guid paymentId,
        ReversePaymentRequest request,
        CancellationToken cancellationToken) =>
        Ok(await payments.ReverseAsync(paymentId, request, cancellationToken));
}
