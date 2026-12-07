using StudentFeeLedger.Application.Abstractions;
using StudentFeeLedger.Application.Contracts;
using StudentFeeLedger.Domain.Entities;
using StudentFeeLedger.Domain.Rules;

namespace StudentFeeLedger.Application.Services;

/// <summary>
/// Taking and reversing money. Both lock the student first, so changes to one account run one at a time.
/// </summary>
public sealed class PaymentService(ILedgerStore store)
{
    public async Task<PaymentResponse> CreateAsync(
        Guid studentId,
        CreatePaymentRequest request,
        CancellationToken ct)
    {
        var receivedAt = LedgerRequestValidator.ValidatePayment(request, DateTimeOffset.UtcNow);

        await using var transaction = await store.BeginTransactionAsync(ct);
        var student = await store.LockStudentAsync(studentId, ct)
            ?? throw new LedgerException(404, "শিক্ষার্থীকে পাওয়া যায়নি।");

        var due = student.TotalPayable - await store.GetPaidAmountAsync(studentId, ct);
        if (request.Amount > due)
        {
            throw new LedgerException(422, $"জমার অঙ্ক বকেয়া {due:N0} টাকার বেশি হতে পারবে না।", "amount");
        }

        // The branch lock keeps receipt numbers gapless: the counter and the payment commit together.
        var branch = await store.LockBranchAsync(request.BranchId, ct)
            ?? throw new LedgerException(422, "নির্বাচিত আদায়কারী শাখাটি পাওয়া যায়নি।", "branchId");

        string receipt;
        try
        {
            receipt = DomainRules.ReceiptNumber(branch.BranchCode, branch.NextReceiptSequence);
        }
        catch (DomainException exception)
        {
            throw new LedgerException(422, exception.Message);
        }

        branch.NextReceiptSequence++;
        var payment = new Payment
        {
            Id = Guid.NewGuid(),
            StudentId = studentId,
            BranchId = branch.Id,
            Amount = request.Amount,
            ReceiptNumber = receipt,
            ReceivedAt = receivedAt
        };
        store.Add(payment);
        await store.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);

        return new PaymentResponse(
            payment.Id, branch.Id, branch.Name, payment.Amount, payment.ReceiptNumber, payment.ReceivedAt, null, null);
    }

    public async Task<PaymentReversalResponse> ReverseAsync(
        Guid paymentId,
        ReversePaymentRequest request,
        CancellationToken ct)
    {
        var reason = LedgerRequestValidator.ValidateReversal(request);
        var payment = await store.FindPaymentAsync(paymentId, ct)
            ?? throw new LedgerException(404, "জমার তথ্যটি পাওয়া যায়নি।");

        await using var transaction = await store.BeginTransactionAsync(ct);
        if (await store.LockStudentAsync(payment.StudentId, ct) is null)
        {
            throw new LedgerException(404, "শিক্ষার্থীকে পাওয়া যায়নি।");
        }

        if (await store.IsReversedAsync(paymentId, ct))
        {
            throw new LedgerException(409, "এই জমাটি আগেই বাতিল করা হয়েছে।");
        }

        store.Add(new Reversal
        {
            Id = Guid.NewGuid(),
            PaymentId = paymentId,
            Reason = reason,
            ReversedAt = DateTimeOffset.UtcNow
        });
        await store.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);

        return new PaymentReversalResponse(payment.Id, true);
    }
}
