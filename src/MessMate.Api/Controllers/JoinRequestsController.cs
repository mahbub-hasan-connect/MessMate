using MessMate.Api.Extensions;
using MessMate.Application.Features.Messes;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace MessMate.Api.Controllers;

/// <summary>Joining a mess by asking its Manager, for people without the invite link or code.</summary>
/// <param name="service">The use-case service this controller delegates to.</param>
[ApiController]
[Route("api/messes")]
[Authorize]
public sealed class JoinRequestsController(JoinRequestService service) : ControllerBase
{
    /// <summary>Name of the rate limit on the open search.</summary>
    public const string SearchLimit = "find-by-manager";

    /// <summary>
    /// Finds messes by the Manager's exact phone number or email. Open to visitors because sign-up needs it,
    /// so it is rate limited: nobody can try out lists of numbers.
    /// </summary>
    [HttpPost("find-by-manager")]
    [AllowAnonymous]
    [EnableRateLimiting(SearchLimit)]
    public async Task<ActionResult<IReadOnlyList<JoinPreviewResponse>>> FindByManager(FindByManagerRequest request, CancellationToken cancellationToken) =>
        Ok(await service.FindByManagerAsync(request.Contact, cancellationToken));

    /// <summary>Sends a request to the Manager of a mess.</summary>
    [HttpPost("join-requests")]
    public async Task<ActionResult<MyJoinRequestResponse>> Send(RequestToJoinRequest request, CancellationToken cancellationToken) =>
        Ok(await service.RequestAsync(User.GetUserId(), request, cancellationToken));

    /// <summary>My request that is waiting or was turned down; JSON null when there is none.</summary>
    [HttpGet("join-requests/mine")]
    public async Task<IActionResult> GetMine(CancellationToken cancellationToken) =>
        new JsonResult(await service.GetMineAsync(User.GetUserId(), cancellationToken));

    /// <summary>Takes back my waiting request.</summary>
    [HttpDelete("join-requests/mine")]
    public async Task<IActionResult> CancelMine(CancellationToken cancellationToken)
    {
        await service.CancelMineAsync(User.GetUserId(), cancellationToken);
        return NoContent();
    }

    /// <summary>Requests waiting for a decision (Manager only).</summary>
    [HttpGet("{messId:guid}/join-requests")]
    public async Task<ActionResult<IReadOnlyList<JoinRequestResponse>>> ListPending(Guid messId, CancellationToken cancellationToken) =>
        Ok(await service.ListPendingAsync(User.GetUserId(), messId, cancellationToken));

    /// <summary>Lets the person in; they are an active member from now (Manager only).</summary>
    [HttpPost("{messId:guid}/join-requests/{requestId:guid}/approve")]
    public async Task<IActionResult> Approve(Guid messId, Guid requestId, CancellationToken cancellationToken)
    {
        await service.DecideAsync(User.GetUserId(), messId, requestId, approve: true, cancellationToken);
        return NoContent();
    }

    /// <summary>Turns the request down (Manager only).</summary>
    [HttpPost("{messId:guid}/join-requests/{requestId:guid}/reject")]
    public async Task<IActionResult> Reject(Guid messId, Guid requestId, CancellationToken cancellationToken)
    {
        await service.DecideAsync(User.GetUserId(), messId, requestId, approve: false, cancellationToken);
        return NoContent();
    }

    /// <summary>Allows or stops new join requests (Manager only).</summary>
    [HttpPut("{messId:guid}/join-requests/allowed")]
    public async Task<ActionResult<MessDetailsResponse>> Allow(Guid messId, AllowJoinRequestsRequest request, CancellationToken cancellationToken) =>
        Ok(await service.AllowAsync(User.GetUserId(), messId, request.Allow, cancellationToken));
}
