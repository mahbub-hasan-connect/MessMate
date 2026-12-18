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
    [Range(0, 10)] decimal Count);

/// <summary>One row of the daily entry sheet.</summary>
/// <param name="MemberId">The member.</param>
/// <param name="Count">Meals that day (0–10).</param>
public sealed record DayMealEntry(Guid MemberId, [Range(0, 10)] decimal Count);

/// <summary>Sets several members' meal counts for one day in one save (the daily entry sheet).</summary>
/// <param name="Date">The day (local date), e.g. "2026-12-12".</param>
/// <param name="Entries">One row per member; each member at most once.</param>
public sealed record SetDayMealsRequest(DateOnly Date, [Required] IReadOnlyList<DayMealEntry> Entries);

/// <summary>A member's saved count for one day.</summary>
/// <param name="MemberId">The member.</param>
/// <param name="Count">Meals that day.</param>
/// <param name="IsCustom">Always true after saving: the count was entered by hand.</param>
public sealed record MemberDayMealsResponse(Guid MemberId, decimal Count, bool IsCustom);

/// <summary>One member's meals on one day.</summary>
/// <param name="Date">The day.</param>
/// <param name="Count">Meals charged that day.</param>
/// <param name="IsCustom">True when someone entered the count; false when it is the mess's auto count.</param>
public sealed record DayMealsResponse(
    DateOnly Date,
    decimal Count,
    bool IsCustom);

/// <summary>
/// One member's row on the meal board. <c>MealsToDate</c> counts days up to today (used for
/// live balances); <c>TotalMeals</c> includes the planned days left in the month.
/// </summary>
public sealed record MemberMealsRow(
    Guid MemberId,
    string FullName,
    decimal TotalMeals,
    decimal MealsToDate,
    IReadOnlyList<DayMealsResponse> Days);

/// <summary>
/// The month's meal board, visible to every active member (FR-PRIV-04: the meal account is public).
/// Days a member had not yet joined (or had already left) are not listed for them.
/// </summary>
public sealed record MealBoardResponse(
    int Year,
    int Month,
    MonthStatus Status,
    decimal TotalMeals,
    decimal MealsToDate,
    IReadOnlyList<MemberMealsRow> Members);
