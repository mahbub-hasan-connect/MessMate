using System.ComponentModel.DataAnnotations;
using MessMate.Domain.Enums;

namespace MessMate.Application.Features.Meals;

// Request and response shapes for the meal endpoints.

/// <summary>
/// Sets one member's meal count for every day in a date range (one day: From = To).
/// The count is stored as a custom entry and always wins over the mess's auto count.
/// </summary>
/// <param name="MemberId">Whose meals to change; leave empty for your own.</param>
/// <param name="From">First day (local date), e.g. "2026-11-24".</param>
/// <param name="To">Last day, inclusive. At most 31 days after <paramref name="From"/>.</param>
/// <param name="Count">Meals per day on these days (0–10; 0 = no meals).</param>
public sealed record SetMealsRequest(
    Guid? MemberId,
    DateOnly From,
    DateOnly To,
    [Range(0, 10)] int Count);

/// <summary>One member's meals on one day.</summary>
/// <param name="Date">The day.</param>
/// <param name="Count">Meals charged that day.</param>
/// <param name="IsCustom">True when someone entered the count; false when it is the mess's auto count.</param>
public sealed record DayMealsResponse(
    DateOnly Date,
    int Count,
    bool IsCustom);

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
