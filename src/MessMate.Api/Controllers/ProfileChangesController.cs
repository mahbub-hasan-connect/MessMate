using MessMate.Api.Extensions;
using MessMate.Application.Features.Profiles;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MessMate.Api.Controllers;

/// <summary>
/// "My profile" inside a mess, and the Manager's approval of members' profile changes.
/// </summary>
/// <param name="service">The use-case service this controller delegates to.</param>
[ApiController]
[Route("api/messes/{messId:guid}")]
[Authorize]
public sealed class ProfileChangesController(ProfileChangeService service) : ControllerBase
{
    /// <summary>The signed-in member's profile and their change request still waiting for approval.</summary>
    [HttpGet("my-profile")]
    public async Task<ActionResult<MyProfileResponse>> GetMine(Guid messId, CancellationToken cancellationToken) =>
        Ok(await service.GetMineAsync(User.GetUserId(), messId, cancellationToken));

    /// <summary>Asks to change the signed-in member's details (applied at once for the Manager).</summary>
    [HttpPut("my-profile")]
    public async Task<ActionResult<ProfileChangeResult>> RequestChange(
        Guid messId,
        SubmitProfileRequest request,
        CancellationToken cancellationToken) =>
        Ok(await service.RequestAsync(User.GetUserId(), messId, request, cancellationToken));

    /// <summary>Profile changes waiting for a decision (Manager only).</summary>
    [HttpGet("profile-changes")]
    public async Task<ActionResult<IReadOnlyList<ProfileChangeResponse>>> ListPending(
        Guid messId,
        CancellationToken cancellationToken) =>
        Ok(await service.ListPendingAsync(User.GetUserId(), messId, cancellationToken));

    /// <summary>Approves a profile change; the member's profile is updated (Manager only).</summary>
    [HttpPost("profile-changes/{requestId:guid}/approve")]
    public async Task<ActionResult<ProfileChangeResponse>> Approve(
        Guid messId,
        Guid requestId,
        CancellationToken cancellationToken) =>
        Ok(await service.DecideAsync(User.GetUserId(), messId, requestId, approve: true, cancellationToken));

    /// <summary>Rejects a profile change; nothing changes (Manager only).</summary>
    [HttpPost("profile-changes/{requestId:guid}/reject")]
    public async Task<ActionResult<ProfileChangeResponse>> Reject(
        Guid messId,
        Guid requestId,
        CancellationToken cancellationToken) =>
        Ok(await service.DecideAsync(User.GetUserId(), messId, requestId, approve: false, cancellationToken));
}
