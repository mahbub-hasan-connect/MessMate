using MessMate.Api.Extensions;
using MessMate.Application.Features.Messes;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MessMate.Api.Controllers;

/// <summary>
/// Creating a mess, its rules, joining with a join code and managing members (FR-REG-04 to FR-REG-09).
/// Thin by design: every permission and business rule lives in <see cref="MessService"/> and the Domain.
/// </summary>
/// <param name="messService">The use-case service this controller delegates to.</param>
[ApiController]
[Route("api/messes")]
[Authorize]
public sealed class MessesController(MessService messService) : ControllerBase
{
    /// <summary>Creates a new mess; you become its Manager.</summary>
    [HttpPost]
    public async Task<ActionResult<MessDetailsResponse>> Create(
        CreateMessRequest request,
        CancellationToken cancellationToken) =>
        Ok(await messService.CreateAsync(User.GetUserId(), request, cancellationToken));

    /// <summary>Every mess you belong to or have applied to.</summary>
    [HttpGet("mine")]
    public async Task<ActionResult<IReadOnlyList<MessSummaryResponse>>> GetMine(CancellationToken cancellationToken) =>
        Ok(await messService.GetMyMessesAsync(User.GetUserId(), cancellationToken));

    /// <summary>Details of a mess you are an active member of. The join code is shown to the Manager only.</summary>
    [HttpGet("{messId:guid}")]
    public async Task<ActionResult<MessDetailsResponse>> GetDetails(Guid messId, CancellationToken cancellationToken) =>
        Ok(await messService.GetDetailsAsync(User.GetUserId(), messId, cancellationToken));

    /// <summary>Changes the meal cut-off time, rent notice day and low-balance threshold (Manager only).</summary>
    [HttpPut("{messId:guid}/settings")]
    public async Task<ActionResult<MessDetailsResponse>> UpdateSettings(
        Guid messId,
        UpdateMessSettingsRequest request,
        CancellationToken cancellationToken) =>
        Ok(await messService.UpdateSettingsAsync(User.GetUserId(), messId, request, cancellationToken));

    /// <summary>Publishes a new version of the mess rules (Manager only).</summary>
    [HttpPost("{messId:guid}/rules")]
    public async Task<ActionResult<RulesResponse>> PublishRules(
        Guid messId,
        PublishRulesRequest request,
        CancellationToken cancellationToken) =>
        Ok(await messService.PublishRulesAsync(User.GetUserId(), messId, request, cancellationToken));

    /// <summary>
    /// Shows a mess's name and current rules for a join code, so the sign-up page can show the
    /// rules before an account exists. Open to anyone with the code; returns nothing private.
    /// </summary>
    [HttpGet("join/{joinCode}")]
    [AllowAnonymous]
    public async Task<ActionResult<JoinPreviewResponse>> PreviewJoin(string joinCode, CancellationToken cancellationToken) =>
        Ok(await messService.PreviewByJoinCodeAsync(joinCode, cancellationToken));

    /// <summary>Joins a mess with its join code; you become an active member at once. Accept the current rules version.</summary>
    [HttpPost("join")]
    public async Task<ActionResult<MembershipResponse>> Join(
        JoinMessRequest request,
        CancellationToken cancellationToken) =>
        Ok(await messService.JoinAsync(User.GetUserId(), request, cancellationToken));

    /// <summary>Accepts the mess's current rules version (after the Manager changed them).</summary>
    [HttpPost("{messId:guid}/rules/accept")]
    public async Task<ActionResult<MessDetailsResponse>> AcceptRules(Guid messId, CancellationToken cancellationToken) =>
        Ok(await messService.AcceptCurrentRulesAsync(User.GetUserId(), messId, cancellationToken));

    /// <summary>Replaces the join code so the old one stops working (Manager only).</summary>
    [HttpPost("{messId:guid}/join-code")]
    public async Task<ActionResult<MessDetailsResponse>> RegenerateJoinCode(Guid messId, CancellationToken cancellationToken) =>
        Ok(await messService.RegenerateJoinCodeAsync(User.GetUserId(), messId, cancellationToken));

    /// <summary>Active members of the mess (no private data). Any active member can view this.</summary>
    [HttpGet("{messId:guid}/members")]
    public async Task<ActionResult<IReadOnlyList<MemberResponse>>> GetMembers(
        Guid messId,
        CancellationToken cancellationToken) =>
        Ok(await messService.GetMembersAsync(User.GetUserId(), messId, cancellationToken));

    /// <summary>A member's full registration details (Manager only; 403 for everyone else).</summary>
    [HttpGet("{messId:guid}/members/{memberId:guid}")]
    public async Task<ActionResult<MemberDetailsResponse>> GetMemberDetails(
        Guid messId,
        Guid memberId,
        CancellationToken cancellationToken) =>
        Ok(await messService.GetMemberDetailsAsync(User.GetUserId(), messId, memberId, cancellationToken));

    /// <summary>Makes a member a co-host (bazar and meals only) or a plain member again (Manager only).</summary>
    [HttpPut("{messId:guid}/members/{memberId:guid}/co-host")]
    public async Task<ActionResult<MemberResponse>> SetCoHost(
        Guid messId,
        Guid memberId,
        SetCoHostRequest request,
        CancellationToken cancellationToken) =>
        Ok(await messService.SetCoHostAsync(User.GetUserId(), messId, memberId, request, cancellationToken));

    /// <summary>Removes a member from the mess; their history is kept (Manager only).</summary>
    [HttpPost("{messId:guid}/members/{memberId:guid}/remove")]
    public async Task<ActionResult<MembershipResponse>> RemoveMember(
        Guid messId,
        Guid memberId,
        CancellationToken cancellationToken) =>
        Ok(await messService.RemoveMemberAsync(User.GetUserId(), messId, memberId, cancellationToken));
}
