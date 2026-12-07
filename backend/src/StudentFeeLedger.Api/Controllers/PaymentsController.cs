using Microsoft.AspNetCore.Mvc;
using StudentFeeLedger.Application.Contracts;
using StudentFeeLedger.Application.Services;

namespace StudentFeeLedger.Api.Controllers;

[ApiController]
[Route("payments")]
[Produces("application/json")]
public sealed class PaymentsController(PaymentService payments) : ControllerBase
{
    [HttpPost("{paymentId:guid}/reversal")]
    public async Task<ActionResult<PaymentReversalResponse>> Reverse(
        Guid paymentId,
        ReversePaymentRequest request,
        CancellationToken cancellationToken) =>
        Ok(await payments.ReverseAsync(paymentId, request, cancellationToken));
}
