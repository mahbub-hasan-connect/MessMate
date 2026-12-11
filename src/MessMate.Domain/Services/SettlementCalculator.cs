using MessMate.Domain.Common;

namespace MessMate.Domain.Services;

/// <summary>What one member used and paid in a month: the input of the settlement.</summary>
/// <param name="MemberId">The member.</param>
/// <param name="Meals">Meals eaten (own meals + guest meals).</param>
/// <param name="Deposit">Money given to the meal fund.</param>
public sealed record MemberUsage(Guid MemberId, int Meals, decimal Deposit);

/// <summary>One member's result.</summary>
/// <param name="MemberId">The member.</param>
/// <param name="Meals">Meals eaten.</param>
/// <param name="MealCost">Meals × meal rate, rounded to 2 decimals.</param>
/// <param name="Deposit">Money given to the meal fund.</param>
/// <param name="Balance">Deposit − meal cost. Positive: the mess owes the member. Negative: the member owes the mess.</param>
public sealed record MemberSettlement(Guid MemberId, int Meals, decimal MealCost, decimal Deposit, decimal Balance);

/// <summary>The whole month's result.</summary>
/// <param name="TotalBazar">Approved bazar cost of the month.</param>
/// <param name="TotalMeals">All meals of all members.</param>
/// <param name="MealRate">Total bazar ÷ total meals, rounded to 2 decimals for display.</param>
/// <param name="Members">One row per member.</param>
public sealed record SettlementResult(
    decimal TotalBazar,
    int TotalMeals,
    decimal MealRate,
    IReadOnlyList<MemberSettlement> Members);

/// <summary>
/// The month-end mess calculation that is usually done by hand:
/// <c>meal rate = total bazar ÷ total meals</c>, then for each member
/// <c>meal cost = meals × meal rate</c> and <c>balance = deposit − meal cost</c>.
/// </summary>
/// <remarks>
/// Pure function: no database, no clock. That makes it easy to unit test every edge case.
/// The meal rate is kept at full precision while costs are calculated, and only each cost is
/// rounded, so a rate like 33.333… does not lose money on every meal.
/// </remarks>
public static class SettlementCalculator
{
    /// <summary>Calculates the meal rate and every member's balance.</summary>
    /// <param name="totalBazar">Approved bazar cost of the month (0 or more).</param>
    /// <param name="members">Meals and deposits of each member.</param>
    public static SettlementResult Calculate(decimal totalBazar, IReadOnlyCollection<MemberUsage> members)
    {
        ArgumentNullException.ThrowIfNull(members);

        if (totalBazar < 0)
        {
            throw new DomainException("Total bazar cannot be negative.");
        }

        if (members.Any(m => m.Meals < 0 || m.Deposit < 0))
        {
            throw new DomainException("Meals and deposits cannot be negative.");
        }

        var totalMeals = members.Sum(m => m.Meals);

        // Why: with no meals there is nothing to divide by; nobody owes anything for meals.
        var exactRate = totalMeals == 0 ? 0m : totalBazar / totalMeals;

        var rows = members
            .Select(m =>
            {
                var cost = Money(m.Meals * exactRate);
                return new MemberSettlement(m.MemberId, m.Meals, cost, m.Deposit, m.Deposit - cost);
            })
            .ToList();

        return new SettlementResult(totalBazar, totalMeals, Money(exactRate), rows);
    }

    // Normal "school" rounding (2.345 → 2.35), not banker's rounding (2.345 → 2.34).
    private static decimal Money(decimal value) => decimal.Round(value, 2, MidpointRounding.AwayFromZero);
}
