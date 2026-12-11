using MessMate.Domain.Common;
using MessMate.Domain.Entities;
using MessMate.Domain.Enums;

namespace MessMate.Tests.Domain;

/// <summary>Unit conversion and bazar entry rules, tested without any services.</summary>
public sealed class BazarDomainTests
{
    private static BazarLineDraft Potato(decimal kg, decimal? unitPrice = 40, decimal? lineTotal = null) =>
        new(Guid.NewGuid(), "Potato", ItemCategory.Vegetables, kg, MeasureUnit.Kg, MeasureUnit.Kg, unitPrice, lineTotal);

    [Theory]
    [InlineData(500.0, MeasureUnit.Gram, MeasureUnit.Kg, 0.5)]
    [InlineData(250.0, MeasureUnit.Millilitre, MeasureUnit.Litre, 0.25)]
    [InlineData(2.0, MeasureUnit.Dozen, MeasureUnit.Piece, 24.0)]
    [InlineData(6.0, MeasureUnit.Piece, MeasureUnit.Dozen, 0.5)]
    [InlineData(3.0, MeasureUnit.Kg, MeasureUnit.Kg, 3.0)]
    public void ToBase_ConvertsToTheItemsUnit(double quantity, MeasureUnit unit, MeasureUnit baseUnit, double expected)
    {
        Assert.Equal((decimal)expected, Units.ToBase((decimal)quantity, unit, baseUnit));
    }

    [Fact]
    public void ToBase_IncompatibleUnits_Throws()
    {
        Assert.Throws<DomainException>(() => Units.ToBase(1, MeasureUnit.Litre, MeasureUnit.Kg));
    }

    [Fact]
    public void Entry_TotalIsTheSumOfLines()
    {
        var month = MonthPeriod.Open(Guid.NewGuid(), 2026, 11);

        var entry = BazarEntry.Create(month, Guid.NewGuid(), new DateOnly(2026, 11, 23), null, [Potato(2), Potato(1.5m)]);

        Assert.Equal(140m, entry.Total);
    }

    [Fact]
    public void Entry_DateOutsideMonth_Throws()
    {
        var month = MonthPeriod.Open(Guid.NewGuid(), 2026, 11);

        Assert.Throws<DomainException>(
            () => BazarEntry.Create(month, Guid.NewGuid(), new DateOnly(2026, 12, 1), null, [Potato(1)]));
    }

    [Fact]
    public void Replace_WithAnInvalidLine_LeavesTheEntryUnchanged()
    {
        var month = MonthPeriod.Open(Guid.NewGuid(), 2026, 11);
        var entry = BazarEntry.Create(month, Guid.NewGuid(), new DateOnly(2026, 11, 23), null, [Potato(2)]);

        Assert.Throws<DomainException>(
            () => entry.Replace(month, new DateOnly(2026, 11, 23), null, [Potato(1), Potato(0)]));

        Assert.Equal(80m, entry.Total);
        Assert.Single(entry.Lines);
    }

    [Fact]
    public void Reject_WithoutReason_Throws_AndStaysPending()
    {
        var month = MonthPeriod.Open(Guid.NewGuid(), 2026, 11);
        var entry = BazarEntry.Create(month, Guid.NewGuid(), new DateOnly(2026, 11, 23), null, [Potato(1)]);

        Assert.Throws<DomainException>(() => entry.Reject(month, Guid.NewGuid(), " "));
        Assert.Equal(BazarStatus.Pending, entry.Status);
    }
}
