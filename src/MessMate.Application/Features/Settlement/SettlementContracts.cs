using MessMate.Domain.Enums;

namespace MessMate.Application.Features.Settlement;

// Request and response shapes for the settlement endpoints.

/// <summary>Body of "close a month".</summary>
/// <param name="Year">Year, for example 2026.</param>
/// <param name="Month">Month, 1-12.</param>
public sealed record CloseMonthRequest(int Year, int Month);

/// <summary>One member's line in the settlement.</summary>
/// <param name="MemberId">The member.</param>
/// <param name="FullName">The member's name.</param>
/// <param name="Meals">Meals eaten so far (own + guest).</param>
/// <param name="MealCost">Meals × meal rate.</param>
/// <param name="Deposit">Money given to the meal fund.</param>
/// <param name="Balance">Deposit − meal cost. Positive: gets money back. Negative: must pay.</param>
public sealed record MemberSettlementRow(
    Guid MemberId,
    string FullName,
    int Meals,
    decimal MealCost,
    decimal Deposit,
    decimal Balance);

/// <summary>
/// A month's settlement. For an open month it is a running estimate (meals up to today);
/// for a closed month it is final.
/// </summary>
/// <param name="Year">Year.</param>
/// <param name="Month">Month (1-12).</param>
/// <param name="Status">Open or Closed.</param>
/// <param name="TotalBazar">Approved bazar cost.</param>
/// <param name="PendingBazar">Bazar cost still waiting for approval (not counted).</param>
/// <param name="PendingBazarCount">Number of bazar entries waiting for approval.</param>
/// <param name="TotalMeals">All meals counted.</param>
/// <param name="MealRate">BDT per meal.</param>
/// <param name="TotalDeposits">All deposits.</param>
/// <param name="CashInHand">Total deposits − total bazar: meal-fund money the Manager should still hold.</param>
/// <param name="Members">One row per member who lived in the mess that month.</param>
public sealed record SettlementResponse(
    int Year,
    int Month,
    MonthStatus Status,
    decimal TotalBazar,
    decimal PendingBazar,
    int PendingBazarCount,
    int TotalMeals,
    decimal MealRate,
    decimal TotalDeposits,
    decimal CashInHand,
    IReadOnlyList<MemberSettlementRow> Members);
