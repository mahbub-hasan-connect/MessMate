using MessMate.Api.Extensions;
using MessMate.Application.Features.Meals;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MessMate.Api.Controllers;

/// <summary>Meal on/off, guest meals and the monthly meal board (FR-MEAL-01 to 05).</summary>
/// <param name="mealService">The use-case service this controller delegates to.</param>
[ApiController]
[Route("api/messes/{messId:guid}/meals")]
[Authorize]
public sealed class MealsController(MealService mealService) : ControllerBase
{
    /// <summary>
    /// Sets meals for a date range. Your own future days: allowed until 10 pm the night before.
    /// Past days or other members: Manager, or a member with Meals edit permission.
    /// </summary>
    [HttpPut]
    public async Task<ActionResult<IReadOnlyList<DayMealsResponse>>> SetMeals(
        Guid messId,
        SetMealsRequest request,
        CancellationToken cancellationToken) =>
        Ok(await mealService.SetMealsAsync(User.GetUserId(), messId, request, cancellationToken));

    /// <summary>The meal board for a month: every member's meals per day and the totals.</summary>
    /// <param name="messId">The mess.</param>
    /// <param name="year">For example 2026.</param>
    /// <param name="month">1–12.</param>
    /// <param name="cancellationToken">Cancelled if the client disconnects.</param>
    [HttpGet]
    public async Task<ActionResult<MealBoardResponse>> GetBoard(
        Guid messId,
        [FromQuery] int year,
        [FromQuery] int month,
        CancellationToken cancellationToken) =>
        Ok(await mealService.GetBoardAsync(User.GetUserId(), messId, year, month, cancellationToken));
}
