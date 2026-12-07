namespace StudentFeeLedger.Domain.Rules;

public static class DomainRules
{
    public static int CalculateDiscount(int totalFee, decimal discountPercent) =>
        decimal.ToInt32(decimal.Round(totalFee * discountPercent / 100m, 0, MidpointRounding.AwayFromZero));

    public static IReadOnlyList<int> AllocateDiscount(IReadOnlyList<int> fees, int totalDiscount)
    {
        if (fees.Count == 0)
        {
            return [];
        }

        var totalFee = fees.Sum();
        if (totalFee == 0 || totalDiscount == 0)
        {
            return fees.Select(_ => 0).ToArray();
        }

        var allocations = fees
            .Select((fee, index) =>
            {
                var exactShare = (decimal)totalDiscount * fee / totalFee;
                var floorShare = decimal.ToInt32(decimal.Floor(exactShare));
                return new { Index = index, Amount = floorShare, Remainder = exactShare - floorShare };
            })
            .ToArray();

        var result = allocations.Select(x => x.Amount).ToArray();
        var remaining = totalDiscount - result.Sum();
        foreach (var allocation in allocations.OrderByDescending(x => x.Remainder).ThenBy(x => x.Index).Take(remaining))
        {
            result[allocation.Index]++;
        }

        return result;
    }

    public static string ReceiptNumber(int branchCode, long sequence)
    {
        if (branchCode is < 1 or > 99 || sequence is < 1 or > 99_999_999)
        {
            throw new DomainException("এই শাখার রসিদ নম্বরের ক্রম শেষ হয়ে গেছে।");
        }

        return $"{branchCode:D2}{sequence:D8}";
    }

    public static (DateTimeOffset Start, DateTimeOffset End) DhakaDayUtc(DateOnly date)
    {
        var start = new DateTimeOffset(date.ToDateTime(TimeOnly.MinValue), TimeSpan.FromHours(6)).ToUniversalTime();
        return (start, start.AddDays(1));
    }

    public static DateOnly DhakaDate(DateTimeOffset value) =>
        DateOnly.FromDateTime(value.ToOffset(TimeSpan.FromHours(6)).DateTime);
}

public sealed class DomainException(string message) : Exception(message)
{
}
