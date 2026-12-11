using MessMate.Api.Extensions;
using MessMate.Application.Features.Settlement;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MessMate.Api.Controllers;

/// <summary>Month-end settlement: meal rate, each member's balance, and closing the month.</summary>
/// <param name="settlementService">The use-case service this controller delegates to.</param>
[ApiController]
[Route("api/messes/{messId:guid}/settlement")]
[Authorize]
public sealed class SettlementController(SettlementService settlementService) : ControllerBase
{
    /// <summary>A month's settlement (running estimate while open, final once closed).</summary>
    [HttpGet]
    public async Task<ActionResult<SettlementResponse>> Get(
        Guid messId,
        [FromQuery] int year,
        [FromQuery] int month,
        CancellationToken cancellationToken) =>
        Ok(await settlementService.GetAsync(User.GetUserId(), messId, year, month, cancellationToken));

    /// <summary>Closes a finished month and fixes its meal rate (Manager only).</summary>
    [HttpPost("close")]
    public async Task<ActionResult<SettlementResponse>> Close(
        Guid messId,
        CloseMonthRequest request,
        CancellationToken cancellationToken) =>
        Ok(await settlementService.CloseMonthAsync(User.GetUserId(), messId, request, cancellationToken));
}
