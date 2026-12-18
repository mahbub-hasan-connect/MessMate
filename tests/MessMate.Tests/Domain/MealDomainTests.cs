using MessMate.Domain.Common;
using MessMate.Domain.Entities;
using MessMate.Domain.Enums;

namespace MessMate.Tests.Domain;

/// <summary>Business rules of the meal and permission entities, tested without any services.</summary>
public sealed class MealDomainTests
{
    private static readonly DateTime Now = new(2026, 11, 23, 9, 0, 0, DateTimeKind.Utc);

    [Fact]
    public void MealChangeDeadline_IsTheEveningBefore_AtTheCutoff()
    {
        var mess = Mess.Create("Green View Mess", Guid.NewGuid(), Now);

        Assert.Equal(new DateTime(2026, 11, 23, 22, 0, 0), mess.MealChangeDeadline(new DateOnly(2026, 11, 24)));
    }

    [Theory]
    [InlineData(21, 59, true)]
    [InlineData(22, 0, false)]
    [InlineData(22, 30, false)]
    public void CanSelfServeMeals_SwitchesAtTheCutoff(int hour, int minute, bool expected)
    {
        var mess = Mess.Create("Green View Mess", Guid.NewGuid(), Now);
        var nowLocal = new DateTime(2026, 11, 23, hour, minute, 0);

        Assert.Equal(expected, mess.CanSelfServeMeals(new DateOnly(2026, 11, 24), nowLocal));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(2)]
    [InlineData(10)]
    public void MealEntry_CountInRange_IsStored(int count)
    {
        var month = MonthPeriod.Open(Guid.NewGuid(), 2026, 11);

        Assert.Equal(count, MealEntry.Create(Guid.NewGuid(), month, new DateOnly(2026, 11, 24), count).Count);
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(11)]
    public void MealEntry_CountOutOfRange_Throws(int count)
    {
        var month = MonthPeriod.Open(Guid.NewGuid(), 2026, 11);

        Assert.Throws<DomainException>(
            () => MealEntry.Create(Guid.NewGuid(), month, new DateOnly(2026, 11, 24), count));
    }

    [Theory]
    [InlineData("0.5")]
    [InlineData("1.5")]
    [InlineData("9.5")]
    public void MealEntry_HalfMeal_IsStored(string count)
    {
        var month = MonthPeriod.Open(Guid.NewGuid(), 2026, 11);
        var value = decimal.Parse(count, System.Globalization.CultureInfo.InvariantCulture);

        Assert.Equal(value, MealEntry.Create(Guid.NewGuid(), month, new DateOnly(2026, 11, 24), value).Count);
    }

    [Theory]
    [InlineData("1.25")]
    [InlineData("0.3")]
    [InlineData("2.75")]
    public void MealEntry_NotWholeOrHalf_Throws(string count)
    {
        var month = MonthPeriod.Open(Guid.NewGuid(), 2026, 11);
        var value = decimal.Parse(count, System.Globalization.CultureInfo.InvariantCulture);

        var error = Assert.Throws<DomainException>(
            () => MealEntry.Create(Guid.NewGuid(), month, new DateOnly(2026, 11, 24), value));
        Assert.Contains("half meals", error.Message);
    }

    [Fact]
    public void MealEntry_DateOutsideMonth_Throws()
    {
        var month = MonthPeriod.Open(Guid.NewGuid(), 2026, 11);

        Assert.Throws<DomainException>(
            () => MealEntry.Create(Guid.NewGuid(), month, new DateOnly(2026, 12, 1), 0));
    }

    [Fact]
    public void MonthPeriod_LastDay_HandlesShortMonths()
    {
        Assert.Equal(new DateOnly(2026, 2, 28), MonthPeriod.Open(Guid.NewGuid(), 2026, 2).LastDay);
    }

    [Fact]
    public void EditPermission_Lifecycle_RequestGrantRevoke()
    {
        var permission = EditPermission.Request(Guid.NewGuid(), Guid.NewGuid(), PermissionArea.Meals, "Fix count", Now);
        Assert.False(permission.IsActive(Now));

        permission.Grant(Guid.NewGuid(), Now.AddHours(2), Now);
        Assert.True(permission.IsActive(Now.AddHours(1)));
        Assert.False(permission.IsActive(Now.AddHours(3))); // expired

        permission.Revoke(Now.AddHours(1));
        Assert.Equal(PermissionStatus.Revoked, permission.Status);
        Assert.False(permission.IsActive(Now.AddHours(1)));
    }

    [Fact]
    public void EditPermission_GrantWithPastExpiry_Throws_AndStaysRequested()
    {
        var permission = EditPermission.Request(Guid.NewGuid(), Guid.NewGuid(), PermissionArea.Bazar, "Fix bazar", Now);

        Assert.Throws<DomainException>(() => permission.Grant(Guid.NewGuid(), Now.AddHours(-1), Now));
        Assert.Equal(PermissionStatus.Requested, permission.Status);
    }

    [Fact]
    public void EditPermission_WithoutReason_Throws()
    {
        Assert.Throws<DomainException>(
            () => EditPermission.Request(Guid.NewGuid(), Guid.NewGuid(), PermissionArea.Meals, " ", Now));
    }
}
