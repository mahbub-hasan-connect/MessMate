using MessMate.Application.Features.Settlement;
using MessMate.Domain.Enums;

namespace MessMate.Application.Features.Dashboard;

// Response shapes for the dashboard endpoint.

/// <summary>The signed-in member's own numbers for the month.</summary>
/// <param name="MemberId">The member.</param>
/// <param name="Role">Manager or Member.</param>
/// <param name="Meals">Meals eaten so far.</param>
/// <param name="MealCost">Meals × meal rate.</param>
/// <param name="Deposit">Money given to the meal fund.</param>
/// <param name="Balance">Deposit − meal cost (negative: must pay).</param>
/// <param name="MonthlyRent">Room rent, kept separate from meal cost.</param>
public sealed record MyMonthSummary(
    Guid MemberId,
    MemberRole Role,
    int Meals,
    decimal MealCost,
    decimal Deposit,
    decimal Balance,
    decimal MonthlyRent);

/// <summary>Approved bazar spending of one category.</summary>
/// <param name="Category">Item category.</param>
/// <param name="Amount">BDT spent.</param>
public sealed record CategorySpend(ItemCategory Category, decimal Amount);

/// <summary>Approved bazar spending of one day.</summary>
/// <param name="Date">The day.</param>
/// <param name="Amount">BDT spent.</param>
public sealed record DailySpend(DateOnly Date, decimal Amount);

/// <summary>Everything the dashboard page shows, in one call.</summary>
/// <param name="MessName">Mess name.</param>
/// <param name="Year">Year.</param>
/// <param name="Month">Month (1-12).</param>
/// <param name="Status">Open or Closed.</param>
/// <param name="MealRate">BDT per meal (running estimate while open).</param>
/// <param name="TotalBazar">Approved bazar cost.</param>
/// <param name="PendingBazarCount">Bazar entries waiting for approval.</param>
/// <param name="TotalMeals">Meals eaten so far by everyone.</param>
/// <param name="TotalDeposits">All deposits.</param>
/// <param name="CashInHand">Deposits − bazar.</param>
/// <param name="MealsToday">Meals the cook must prepare today (null when viewing another month).</param>
/// <param name="Me">The signed-in member's numbers.</param>
/// <param name="BazarByCategory">Spending per category, largest first.</param>
/// <param name="DailyBazar">Spending per day, in date order.</param>
/// <param name="Members">Every member's settlement line.</param>
public sealed record DashboardResponse(
    string MessName,
    int Year,
    int Month,
    MonthStatus Status,
    decimal MealRate,
    decimal TotalBazar,
    int PendingBazarCount,
    int TotalMeals,
    decimal TotalDeposits,
    decimal CashInHand,
    int? MealsToday,
    MyMonthSummary Me,
    IReadOnlyList<CategorySpend> BazarByCategory,
    IReadOnlyList<DailySpend> DailyBazar,
    IReadOnlyList<MemberSettlementRow> Members);
