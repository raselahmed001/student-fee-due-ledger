using NSubstitute;
using StudentFeeLedger.Application.Abstractions;
using StudentFeeLedger.Application.Contracts;
using StudentFeeLedger.Application.Services;
using StudentFeeLedger.Domain.Entities;

namespace StudentFeeLedger.Tests;

public sealed class PaymentServiceTests
{
    private readonly ILedgerStore store = Substitute.For<ILedgerStore>();
    private readonly ILedgerTransaction transaction = Substitute.For<ILedgerTransaction>();
    private readonly Student student = new() { Id = Guid.NewGuid(), TotalPayable = 1000 };
    private readonly Branch branch = new() { Id = Guid.NewGuid(), BranchCode = 7, NextReceiptSequence = 42 };

    public PaymentServiceTests()
    {
        store.BeginTransactionAsync(default).ReturnsForAnyArgs(transaction);
        store.LockStudentAsync(student.Id, default).ReturnsForAnyArgs(student);
        store.LockBranchAsync(branch.Id, default).ReturnsForAnyArgs(branch);
        store.GetPaidAmountAsync(student.Id, default).ReturnsForAnyArgs(600);
    }

    private Task<PaymentResponse> Pay(int amount) =>
        new PaymentService(store).CreateAsync(student.Id, new CreatePaymentRequest(branch.Id, amount, null), default);

    [Fact]
    public async Task Create_IssuesNextReceiptAndCommits()
    {
        var payment = await Pay(400);

        Assert.Equal("0700000042", payment.ReceiptNumber);
        Assert.Equal(43, branch.NextReceiptSequence);
        store.Received(1).Add(Arg.Is<Payment>(x => x.Amount == 400 && x.StudentId == student.Id));
        await transaction.Received(1).CommitAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Create_MoreThanDue_SavesNothingAndKeepsReceiptNumber()
    {
        var exception = await Assert.ThrowsAsync<LedgerException>(() => Pay(401));

        Assert.Equal(422, exception.StatusCode);
        Assert.Equal(42, branch.NextReceiptSequence);
        await store.DidNotReceiveWithAnyArgs().SaveChangesAsync(default);
        await transaction.DidNotReceiveWithAnyArgs().CommitAsync(default);
    }

    [Fact]
    public async Task Reverse_AlreadyReversed_ReturnsConflict()
    {
        var payment = new Payment { Id = Guid.NewGuid(), StudentId = student.Id };
        store.FindPaymentAsync(payment.Id, default).ReturnsForAnyArgs(payment);
        store.IsReversedAsync(payment.Id, default).ReturnsForAnyArgs(true);

        var exception = await Assert.ThrowsAsync<LedgerException>(() =>
            new PaymentService(store).ReverseAsync(payment.Id, new ReversePaymentRequest("wrong"), default));

        Assert.Equal(409, exception.StatusCode);
        store.DidNotReceive().Add(Arg.Any<Reversal>());
    }
}
