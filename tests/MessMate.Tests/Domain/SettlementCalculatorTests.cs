using MessMate.Domain.Common;
using MessMate.Domain.Entities;
using MessMate.Domain.Enums;
using MessMate.Domain.Services;

namespace MessMate.Tests.Domain;

/// <summary>The month-end maths: meal rate, meal cost and balance, plus closing a month.</summary>
public sealed class SettlementCalculatorTests
{
    private static readonly Guid A = Guid.NewGuid();
    private static readonly Guid B = Guid.NewGuid();
    private static readonly Guid C = Guid.NewGuid();

    [Fact]
    public void MealRate_IsTotalBazarDividedByTotalMeals()
    {
        // 6000 ÷ (60 + 90 + 50 = 200 meals) = 30 per meal
        var result = SettlementCalculator.Calculate(6000m,
        [
            new MemberUsage(A, 60, 2000m),
            new MemberUsage(B, 90, 2000m),
            new MemberUsage(C, 50, 2000m),
        ]);

        Assert.Equal(200, result.TotalMeals);
        Assert.Equal(30m, result.MealRate);
    }

    [Fact]
    public void HalfMeals_CountInTheMealRate()
    {
        // 1000 ÷ (2.5 + 1.5 = 4 meals) = 250 per meal; A eats 2.5 → 625
        var result = SettlementCalculator.Calculate(1000m,
        [
            new MemberUsage(A, 2.5m, 700m),
            new MemberUsage(B, 1.5m, 300m),
        ]);

        Assert.Equal(4m, result.TotalMeals);
        Assert.Equal(250m, result.MealRate);
        Assert.Equal(625m, result.Members.Single(m => m.MemberId == A).MealCost);
        Assert.Equal(75m, result.Members.Single(m => m.MemberId == A).Balance);
    }

    [Fact]
    public void Balance_IsDepositMinusMealCost()
    {
        var result = SettlementCalculator.Calculate(6000m,
        [
            new MemberUsage(A, 60, 2000m), // cost 1800 → gets back 200
            new MemberUsage(B, 90, 2000m), // cost 2700 → owes 700
            new MemberUsage(C, 50, 2000m), // cost 1500 → gets back 500
        ]);

        Assert.Equal(200m, result.Members.Single(m => m.MemberId == A).Balance);
        Assert.Equal(-700m, result.Members.Single(m => m.MemberId == B).Balance);
        Assert.Equal(500m, result.Members.Single(m => m.MemberId == C).Balance);
        Assert.Equal(6000m, result.Members.Sum(m => m.MealCost));
    }

    [Fact]
    public void RepeatingRate_IsRoundedOnlyAtTheEnd()
    {
        // 1000 ÷ 3 meals = 333.333…; each cost is rounded on its own, not 333.33 × meals.
        var result = SettlementCalculator.Calculate(1000m,
        [
            new MemberUsage(A, 1, 0m),
            new MemberUsage(B, 2, 0m),
        ]);

        Assert.Equal(333.33m, result.MealRate);
        Assert.Equal(333.33m, result.Members.Single(m => m.MemberId == A).MealCost);
        Assert.Equal(666.67m, result.Members.Single(m => m.MemberId == B).MealCost);
    }

    [Fact]
    public void NoMeals_GivesZeroRate_AndDepositIsFullyReturned()
    {
        var result = SettlementCalculator.Calculate(500m, [new MemberUsage(A, 0, 1000m)]);

        Assert.Equal(0m, result.MealRate);
        Assert.Equal(1000m, result.Members.Single().Balance);
    }

    [Fact]
    public void NoMembers_GivesEmptyResult()
    {
        var result = SettlementCalculator.Calculate(0m, []);

        Assert.Empty(result.Members);
        Assert.Equal(0m, result.MealRate);
    }

    [Fact]
    public void NegativeInput_IsRejected()
    {
        Assert.Throws<DomainException>(() => SettlementCalculator.Calculate(-1m, []));
        Assert.Throws<DomainException>(() => SettlementCalculator.Calculate(100m, [new MemberUsage(A, -1, 0m)]));
    }

    [Fact]
    public void ClosingAMonth_FixesTheRate_AndLocksIt()
    {
        var month = MonthPeriod.Open(Guid.NewGuid(), 2026, 11);

        month.Close(30m, new DateTime(2026, 12, 1, 4, 0, 0, DateTimeKind.Utc));

        Assert.Equal(MonthStatus.Closed, month.Status);
        Assert.Equal(30m, month.MealRate);
        Assert.Throws<DomainException>(() => month.Close(31m, DateTime.UtcNow));
        Assert.Throws<DomainException>(() => Deposit.Record(month, Guid.NewGuid(), 100m, new DateOnly(2026, 11, 5), null, Guid.NewGuid()));
    }
}
