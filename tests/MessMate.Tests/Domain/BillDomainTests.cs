using MessMate.Domain.Common;
using MessMate.Domain.Entities;
using MessMate.Domain.Enums;
using MessMate.Domain.Services;

namespace MessMate.Tests.Domain;

/// <summary>The shared-bill entity and the equal split, tested without any services.</summary>
public sealed class BillDomainTests
{
    [Fact]
    public void SplitEqually_DividesTheBillAmongResidents()
    {
        var (a, b) = (Guid.NewGuid(), Guid.NewGuid());

        var shares = BillSplitter.SplitEqually(1500m, [a, b]);

        Assert.Equal(750m, shares[a]);
        Assert.Equal(750m, shares[b]);
    }

    [Fact]
    public void SplitEqually_RoundsEachShareToTwoDecimals()
    {
        var residents = new[] { Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid() };

        var shares = BillSplitter.SplitEqually(1000m, residents);

        Assert.All(residents, id => Assert.Equal(333.33m, shares[id])); // 1000 ÷ 3 = 333.333…
        Assert.Equal(0.67m, BillSplitter.SplitEqually(2m, residents).Values.First()); // 0.666… rounds up
    }

    [Fact]
    public void SplitEqually_RoundsHalfAwayFromZero()
    {
        var residents = new[] { Guid.NewGuid(), Guid.NewGuid() };

        Assert.Equal(0.01m, BillSplitter.SplitEqually(0.01m, residents).Values.First()); // 0.005 → 0.01
    }

    [Fact]
    public void SplitEqually_NoResidents_ReturnsEmpty()
    {
        Assert.Empty(BillSplitter.SplitEqually(1000m, []));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-5)]
    [InlineData(1_000_001)]
    public void Record_AmountOutOfRange_Throws(decimal amount)
    {
        var month = MonthPeriod.Open(Guid.NewGuid(), 2026, 11);

        Assert.Throws<DomainException>(() =>
            Bill.Record(month, BillCategory.Electricity, amount, new DateOnly(2026, 11, 5), null, Guid.NewGuid()));
    }

    [Fact]
    public void Record_DateOutsideMonth_Throws()
    {
        var month = MonthPeriod.Open(Guid.NewGuid(), 2026, 11);

        Assert.Throws<DomainException>(() =>
            Bill.Record(month, BillCategory.Gas, 1200m, new DateOnly(2026, 12, 1), null, Guid.NewGuid()));
    }

    [Fact]
    public void Record_UnknownCategory_Throws()
    {
        var month = MonthPeriod.Open(Guid.NewGuid(), 2026, 11);

        Assert.Throws<DomainException>(() =>
            Bill.Record(month, (BillCategory)99, 1200m, new DateOnly(2026, 11, 5), null, Guid.NewGuid()));
    }
}
