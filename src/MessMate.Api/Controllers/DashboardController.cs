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
    /// <summary>My own dashboard for a month: my meal account, other bills and net balance (any member).</summary>
    [HttpGet("me")]
    public async Task<ActionResult<MyDashboardResponse>> GetMine(
        Guid messId,
        [FromQuery] int year,
        [FromQuery] int month,
        CancellationToken cancellationToken) =>
        Ok(await dashboardService.GetMineAsync(User.GetUserId(), messId, year, month, cancellationToken));

    /// <summary>The mess overview (general dashboard) for a month: meal rate, totals, charts and every member's meal account. No private data.</summary>
    [HttpGet]
    public async Task<ActionResult<DashboardResponse>> Get(
        Guid messId,
        [FromQuery] int year,
        [FromQuery] int month,
        CancellationToken cancellationToken) =>
        Ok(await dashboardService.GetAsync(User.GetUserId(), messId, year, month, cancellationToken));
}
