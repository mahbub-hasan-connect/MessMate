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
    public void SplitEqually_ThreeMembers_EvenBill_EachPaysAThird()
    {
        var residents = new[] { Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid() };

        var shares = BillSplitter.SplitEqually(1500m, residents);

        Assert.All(residents, id => Assert.Equal(500m, shares[id]));
    }

    [Fact]
    public void SplitEqually_UnevenBill_SharesAddUpExactly_LeftoverPaisaToTheFirstResidents()
    {
        var residents = new[] { Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid() };

        var shares = BillSplitter.SplitEqually(1000m, residents); // 1000 ÷ 3 = 333.333…

        Assert.Equal([333.34m, 333.33m, 333.33m], residents.Select(id => shares[id]));
        Assert.Equal(1000m, shares.Values.Sum());

        var small = BillSplitter.SplitEqually(2m, residents); // 0.666… each
        Assert.Equal([0.67m, 0.67m, 0.66m], residents.Select(id => small[id]));
    }

    [Fact]
    public void SplitEqually_OnePaisaBetweenTwo_GoesToTheFirst()
    {
        var residents = new[] { Guid.NewGuid(), Guid.NewGuid() };

        var shares = BillSplitter.SplitEqually(0.01m, residents);

        Assert.Equal([0.01m, 0m], residents.Select(id => shares[id]));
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

    [Fact]
    public void Split_FixedSharesFirst_TheRestEqually()
    {
        Guid a = Guid.NewGuid(), b = Guid.NewGuid(), c = Guid.NewGuid();

        var shares = BillSplitter.Split(20000m, [a, b, c], new Dictionary<Guid, decimal> { [a] = 8000m });

        Assert.Equal((8000m, 6000m, 6000m), (shares[a], shares[b], shares[c]));
    }

    [Fact]
    public void Split_EveryoneFixed_MustMatchTheBill()
    {
        Guid a = Guid.NewGuid(), b = Guid.NewGuid();

        Assert.Throws<DomainException>(() => BillSplitter.Split(1000m, [a, b], new Dictionary<Guid, decimal> { [a] = 400m, [b] = 400m }));
        Assert.Equal(1000m, BillSplitter.Split(1000m, [a, b], new Dictionary<Guid, decimal> { [a] = 600m, [b] = 400m }).Values.Sum());
    }

    [Fact]
    public void Split_FixedMoreThanTheBill_Throws()
    {
        var a = Guid.NewGuid();

        Assert.Throws<DomainException>(() => BillSplitter.Split(100m, [a], new Dictionary<Guid, decimal> { [a] = 150m }));
    }

    [Fact]
    public void CustomBill_KeepsItsCleanedName()
    {
        var month = MonthPeriod.Open(Guid.NewGuid(), 2026, 11);

        var bill = Bill.Record(month, BillCategory.Custom, 500m, new DateOnly(2026, 11, 5), null, Guid.NewGuid(), null, "  Cleaning   bill ");

        Assert.Equal("Cleaning bill", bill.CustomName);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("   ")]
    public void CustomBill_WithoutAName_Throws(string? name)
    {
        var month = MonthPeriod.Open(Guid.NewGuid(), 2026, 11);

        var error = Assert.Throws<DomainException>(() =>
            Bill.Record(month, BillCategory.Custom, 500m, new DateOnly(2026, 11, 5), null, Guid.NewGuid(), null, name));
        Assert.Contains("Bill name", error.Message);
    }

    [Fact]
    public void CustomBill_NameLongerThan40_Throws()
    {
        var month = MonthPeriod.Open(Guid.NewGuid(), 2026, 11);

        Assert.Throws<DomainException>(() =>
            Bill.Record(month, BillCategory.Custom, 500m, new DateOnly(2026, 11, 5), null, Guid.NewGuid(), null, new string('a', 41)));
    }

    [Fact]
    public void StandardBill_IgnoresAName()
    {
        var month = MonthPeriod.Open(Guid.NewGuid(), 2026, 11);

        var bill = Bill.Record(month, BillCategory.Gas, 500m, new DateOnly(2026, 11, 5), null, Guid.NewGuid(), null, "Cleaning");

        Assert.Null(bill.CustomName);
    }
}
