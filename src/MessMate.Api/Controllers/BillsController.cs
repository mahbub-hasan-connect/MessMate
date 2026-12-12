using MessMate.Api.Extensions;
using MessMate.Application.Features.Bills;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MessMate.Api.Controllers;

/// <summary>
/// Shared bills (electricity, gas, cook, Eid bonus, ...): recorded by the Manager, visible to
/// every member, plus each member's own rent and bill shares.
/// </summary>
/// <param name="billService">The use-case service this controller delegates to.</param>
[ApiController]
[Route("api/messes/{messId:guid}/bills")]
[Authorize]
public sealed class BillsController(BillService billService) : ControllerBase
{
    /// <summary>A month's shared bills and their total.</summary>
    [HttpGet]
    public async Task<ActionResult<BillMonthResponse>> ListMonth(
        Guid messId,
        [FromQuery] int year,
        [FromQuery] int month,
        CancellationToken cancellationToken) =>
        Ok(await billService.ListMonthAsync(User.GetUserId(), messId, year, month, cancellationToken));

    /// <summary>My room rent and my share of each bill category for a month.</summary>
    [HttpGet("mine")]
    public async Task<ActionResult<MyBillsResponse>> Mine(
        Guid messId,
        [FromQuery] int year,
        [FromQuery] int month,
        CancellationToken cancellationToken) =>
        Ok(await billService.GetMineAsync(User.GetUserId(), messId, year, month, cancellationToken));

    /// <summary>Every resident's rent and bill shares for a month (Manager only).</summary>
    [HttpGet("members")]
    public async Task<ActionResult<IReadOnlyList<MemberBillsRow>>> Members(
        Guid messId,
        [FromQuery] int year,
        [FromQuery] int month,
        CancellationToken cancellationToken) =>
        Ok(await billService.GetMembersAsync(User.GetUserId(), messId, year, month, cancellationToken));

    /// <summary>Records a shared bill (Manager only).</summary>
    [HttpPost]
    public async Task<ActionResult<BillResponse>> Record(
        Guid messId,
        RecordBillRequest request,
        CancellationToken cancellationToken) =>
        Ok(await billService.RecordAsync(User.GetUserId(), messId, request, cancellationToken));

    /// <summary>Removes a wrongly entered bill while its month is open (Manager only).</summary>
    [HttpDelete("{billId:guid}")]
    public async Task<IActionResult> Delete(Guid messId, Guid billId, CancellationToken cancellationToken)
    {
        await billService.DeleteAsync(User.GetUserId(), messId, billId, cancellationToken);
        return NoContent();
    }
}
