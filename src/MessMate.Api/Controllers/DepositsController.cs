using MessMate.Api.Extensions;
using MessMate.Application.Features.Deposits;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MessMate.Api.Controllers;

/// <summary>Meal-fund deposits: recorded by the Manager, visible to every member.</summary>
/// <param name="depositService">The use-case service this controller delegates to.</param>
[ApiController]
[Route("api/messes/{messId:guid}/deposits")]
[Authorize]
public sealed class DepositsController(DepositService depositService) : ControllerBase
{
    /// <summary>A month's deposits and their total.</summary>
    [HttpGet]
    public async Task<ActionResult<DepositMonthResponse>> ListMonth(
        Guid messId,
        [FromQuery] int year,
        [FromQuery] int month,
        CancellationToken cancellationToken) =>
        Ok(await depositService.ListMonthAsync(User.GetUserId(), messId, year, month, cancellationToken));

    /// <summary>Records money a member gave to the meal fund (Manager only).</summary>
    [HttpPost]
    public async Task<ActionResult<DepositResponse>> Record(
        Guid messId,
        RecordDepositRequest request,
        CancellationToken cancellationToken) =>
        Ok(await depositService.RecordAsync(User.GetUserId(), messId, request, cancellationToken));

    /// <summary>Removes a wrongly entered deposit while its month is open (Manager only).</summary>
    [HttpDelete("{depositId:guid}")]
    public async Task<IActionResult> Delete(Guid messId, Guid depositId, CancellationToken cancellationToken)
    {
        await depositService.DeleteAsync(User.GetUserId(), messId, depositId, cancellationToken);
        return NoContent();
    }
}
