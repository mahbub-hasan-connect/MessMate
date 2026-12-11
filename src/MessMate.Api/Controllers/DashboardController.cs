using MessMate.Api.Extensions;
using MessMate.Application.Features.Dashboard;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MessMate.Api.Controllers;

/// <summary>The dashboard: one call with everything the home page shows.</summary>
/// <param name="dashboardService">The use-case service this controller delegates to.</param>
[ApiController]
[Route("api/messes/{messId:guid}/dashboard")]
[Authorize]
public sealed class DashboardController(DashboardService dashboardService) : ControllerBase
{
    /// <summary>Dashboard for a month: meal rate, balances, today's meals, bazar spending.</summary>
    [HttpGet]
    public async Task<ActionResult<DashboardResponse>> Get(
        Guid messId,
        [FromQuery] int year,
        [FromQuery] int month,
        CancellationToken cancellationToken) =>
        Ok(await dashboardService.GetAsync(User.GetUserId(), messId, year, month, cancellationToken));
}
