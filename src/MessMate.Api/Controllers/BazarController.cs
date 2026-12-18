using MessMate.Api.Extensions;
using MessMate.Application.Features.Bazar;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MessMate.Api.Controllers;

/// <summary>Bazar (shopping) entries and the Manager's approval (FR-BAZ-03 to 10).</summary>
/// <param name="bazarService">The use-case service this controller delegates to.</param>
[ApiController]
[Route("api/messes/{messId:guid}/bazar")]
[Authorize]
public sealed class BazarController(BazarService bazarService) : ControllerBase
{
    /// <summary>A month's bazar list with approved and pending totals.</summary>
    /// <param name="messId">The mess.</param>
    /// <param name="year">For example 2026.</param>
    /// <param name="month">1–12.</param>
    /// <param name="cancellationToken">Cancelled if the client disconnects.</param>
    [HttpGet]
    public async Task<ActionResult<BazarMonthResponse>> ListMonth(
        Guid messId,
        [FromQuery] int year,
        [FromQuery] int month,
        CancellationToken cancellationToken) =>
        Ok(await bazarService.ListMonthAsync(User.GetUserId(), messId, year, month, cancellationToken));

    /// <summary>One bazar entry with its lines.</summary>
    [HttpGet("{entryId:guid}")]
    public async Task<ActionResult<BazarEntryResponse>> Get(Guid messId, Guid entryId, CancellationToken cancellationToken) =>
        Ok(await bazarService.GetAsync(User.GetUserId(), messId, entryId, cancellationToken));

    /// <summary>Records a bazar entry; it waits for the Manager's approval.</summary>
    [HttpPost]
    public async Task<ActionResult<BazarEntryResponse>> Create(
        Guid messId,
        CreateBazarRequest request,
        CancellationToken cancellationToken) =>
        Ok(await bazarService.CreateAsync(User.GetUserId(), messId, request, cancellationToken));

    /// <summary>Replaces an entry's date, note and lines.</summary>
    [HttpPut("{entryId:guid}")]
    public async Task<ActionResult<BazarEntryResponse>> Update(
        Guid messId,
        Guid entryId,
        UpdateBazarRequest request,
        CancellationToken cancellationToken) =>
        Ok(await bazarService.UpdateAsync(User.GetUserId(), messId, entryId, request, cancellationToken));

    /// <summary>Deletes an entry.</summary>
    [HttpDelete("{entryId:guid}")]
    public async Task<IActionResult> Delete(Guid messId, Guid entryId, CancellationToken cancellationToken)
    {
        await bazarService.DeleteAsync(User.GetUserId(), messId, entryId, cancellationToken);
        return NoContent();
    }

    /// <summary>Approves a pending entry so it counts in the meal rate (Manager, or a co-host for others' bazar).</summary>
    [HttpPost("{entryId:guid}/approve")]
    public async Task<ActionResult<BazarEntryResponse>> Approve(Guid messId, Guid entryId, CancellationToken cancellationToken) =>
        Ok(await bazarService.ApproveAsync(User.GetUserId(), messId, entryId, cancellationToken));

    /// <summary>Rejects a pending entry; the note (reason) is required (Manager, or a co-host for others' bazar).</summary>
    [HttpPost("{entryId:guid}/reject")]
    public async Task<ActionResult<BazarEntryResponse>> Reject(
        Guid messId,
        Guid entryId,
        BazarDecisionRequest request,
        CancellationToken cancellationToken) =>
        Ok(await bazarService.RejectAsync(User.GetUserId(), messId, entryId, request, cancellationToken));
}
