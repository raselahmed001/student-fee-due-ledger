using StudentFeeLedger.Domain.Rules;

namespace StudentFeeLedger.Tests;

public sealed class DomainRulesTests
{
    [Theory]
    [InlineData(500, 17.5, 88)]
    [InlineData(1, 50, 1)]
    [InlineData(999, 0, 0)]
    [InlineData(1250, 100, 1250)]
    public void CalculateDiscount_RoundsHalfUp(int fee, decimal percent, int expected)
    {
        Assert.Equal(expected, DomainRules.CalculateDiscount(fee, percent));
    }

    [Fact]
    public void AllocateDiscount_PreservesTotalAndUsesStableTieBreak()
    {
        var result = DomainRules.AllocateDiscount([100, 100, 100], 2);

        Assert.Equal([1, 1, 0], result);
        Assert.Equal(2, result.Sum());
    }

    [Fact]
    public void AllocateDiscount_ProportionsDiscountAcrossUnequalFees()
    {
        var result = DomainRules.AllocateDiscount([100, 200], 15);

        Assert.Equal([5, 10], result);
    }

    [Fact]
    public void ReceiptNumber_ContainsBranchPrefixAndEightDigitSequence()
    {
        Assert.Equal("0300000042", DomainRules.ReceiptNumber(3, 42));
    }

    [Fact]
    public void ReceiptNumber_RejectsSequenceThatWouldExceedTenDigits()
    {
        Assert.Throws<DomainException>(() => DomainRules.ReceiptNumber(1, 100_000_000));
    }

    [Fact]
    public void DhakaDayUtc_UsesBangladeshMidnightBoundaries()
    {
        var (start, end) = DomainRules.DhakaDayUtc(new DateOnly(2026, 12, 7));

        Assert.Equal(new DateTimeOffset(2026, 12, 6, 18, 0, 0, TimeSpan.Zero), start);
        Assert.Equal(new DateTimeOffset(2026, 12, 7, 18, 0, 0, TimeSpan.Zero), end);
    }
}
