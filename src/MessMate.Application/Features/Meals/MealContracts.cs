using MessMate.Domain.Entities;
using MessMate.Domain.Enums;

namespace MessMate.Application.Features.Meals;

// Request and response shapes for the meal endpoints.

/// <summary>
/// Sets the meals for one member over a date range (one day: From = To).
/// Turn meals off: all three false. Turn back on: all three true. Guests: GuestMeals &gt; 0.
/// </summary>
/// <param name="MemberId">Whose meals to change; leave empty for your own.</param>
/// <param name="From">First day (local date), e.g. "2026-11-24".</param>
/// <param name="To">Last day, inclusive. At most 31 days after <paramref name="From"/>.</param>
/// <param name="Breakfast">Takes breakfast on these days.</param>
/// <param name="Lunch">Takes lunch on these days.</param>
/// <param name="Dinner">Takes dinner on these days.</param>
/// <param name="GuestMeals">Guest meals per day, charged to this member (0–20).</param>
public sealed record SetMealsRequest(
    Guid? MemberId,
    DateOnly From,
    DateOnly To,
    bool Breakfast,
    bool Lunch,
    bool Dinner,
    int GuestMeals);

/// <summary>One member's meals on one day.</summary>
public sealed record DayMealsResponse(
    DateOnly Date,
    bool Breakfast,
    bool Lunch,
    bool Dinner,
    int GuestMeals,
    int Total)
{
    internal static DayMealsResponse From(DateOnly date, MealSelection selection) => new(
        date,
        selection.Breakfast,
        selection.Lunch,
        selection.Dinner,
        selection.GuestMeals,
        selection.Total);
}

/// <summary>
/// One member's row on the meal board. <c>MealsToDate</c> counts days up to today (used for
/// live balances); <c>TotalMeals</c> includes the planned days left in the month.
/// </summary>
public sealed record MemberMealsRow(
    Guid MemberId,
    string FullName,
    int TotalMeals,
    int MealsToDate,
    IReadOnlyList<DayMealsResponse> Days);

/// <summary>
/// The month's meal board, visible to every active member (FR-PRIV-04: the meal account is public).
/// Days a member had not yet joined (or had already left) are not listed for them.
/// </summary>
public sealed record MealBoardResponse(
    int Year,
    int Month,
    MonthStatus Status,
    int TotalMeals,
    int MealsToDate,
    IReadOnlyList<MemberMealsRow> Members);
