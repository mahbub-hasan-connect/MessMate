using MessMate.Application.Features.Dashboard;
using MessMate.Domain.Common;
using MessMate.Domain.Entities;
using MessMate.Domain.Enums;

namespace MessMate.Tests.Domain;

/// <summary>Item names are compared ignoring case and spaces, so charts never split one item.</summary>
public sealed class ItemNamesTests
{
    [Theory]
    [InlineData("RICE", "rice")]
    [InlineData("  RicE ", "rice")]
    [InlineData("Red   Chilli", "red chilli")]
    public void Key_IgnoresCaseAndSpaces(string name, string key) => Assert.Equal(key, ItemNames.Key(name));

    [Theory]
    [InlineData("red CHILLI", "Red Chilli")]
    [InlineData("  potato ", "Potato")]
    public void Canonical_CapitalisesEachWord(string name, string canonical) => Assert.Equal(canonical, ItemNames.Canonical(name));

    [Fact]
    public void SpendingPerItem_AddsUpEverySpellingOfAName()
    {
        var month = MonthPeriod.Open(Guid.NewGuid(), 2026, 11);
        BazarEntry Entry(int day, string name, decimal total) => BazarEntry.Create(
            month, Guid.NewGuid(), new DateOnly(2026, 11, day), null,
            [new BazarLineDraft(null, name, ItemCategory.Grocery, 1, MeasureUnit.Kg, MeasureUnit.Kg, null, total)]);

        var items = DashboardService.ByItem([Entry(1, "rice", 100), Entry(2, "RICE", 50), Entry(3, "Rice", 25), Entry(3, "Egg", 10)]);

        Assert.Equal(2, items.Count);
        Assert.Equal(new ItemSpend("Rice", 175m), items[0]); // labelled with the newest spelling
    }

    [Fact]
    public void SpendingPerItem_GroupsTheSmallestAsOthers()
    {
        var month = MonthPeriod.Open(Guid.NewGuid(), 2026, 11);
        var entries = Enumerable.Range(1, 12).Select(i => BazarEntry.Create(
            month, Guid.NewGuid(), new DateOnly(2026, 11, 1), null,
            [new BazarLineDraft(null, $"Item {i}", ItemCategory.Grocery, 1, MeasureUnit.Kg, MeasureUnit.Kg, null, i * 10)]));

        var items = DashboardService.ByItem(entries);

        Assert.Equal(DashboardService.TopItems, items.Count);
        Assert.Equal("Others", items[^1].Name);
        Assert.Equal(Enumerable.Range(1, 12).Sum(i => i * 10m), items.Sum(i => i.Amount));
    }
}
