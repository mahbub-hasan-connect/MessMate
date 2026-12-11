using MessMate.Api.Extensions;
using MessMate.Application.Features.Messes;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MessMate.Api.Controllers;

/// <summary>
/// Creating a mess, its rules, and the join → review → move-in flow (FR-REG-04 to FR-REG-09).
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

    /// <summary>Shows a mess's name and current rules for a join code, before applying.</summary>
    [HttpGet("join/{joinCode}")]
    public async Task<ActionResult<JoinPreviewResponse>> PreviewJoin(string joinCode, CancellationToken cancellationToken) =>
        Ok(await messService.PreviewByJoinCodeAsync(joinCode, cancellationToken));

    /// <summary>Applies to join a mess. Submit your profile first and accept the current rules version.</summary>
    [HttpPost("join")]
    public async Task<ActionResult<MembershipResponse>> Apply(
        ApplyToJoinRequest request,
        CancellationToken cancellationToken) =>
        Ok(await messService.ApplyAsync(User.GetUserId(), request, cancellationToken));

    /// <summary>Pending and approved applications with applicant profiles (Manager only).</summary>
    [HttpGet("{messId:guid}/applications")]
    public async Task<ActionResult<IReadOnlyList<ApplicationResponse>>> GetApplications(
        Guid messId,
        CancellationToken cancellationToken) =>
        Ok(await messService.GetApplicationsAsync(User.GetUserId(), messId, cancellationToken));

    /// <summary>Active members of the mess (no private data). Any active member can view this.</summary>
    [HttpGet("{messId:guid}/members")]
    public async Task<ActionResult<IReadOnlyList<MemberResponse>>> GetMembers(
        Guid messId,
        CancellationToken cancellationToken) =>
        Ok(await messService.GetMembersAsync(User.GetUserId(), messId, cancellationToken));

    /// <summary>Approves a pending application (Manager only). The note is optional.</summary>
    [HttpPost("{messId:guid}/members/{memberId:guid}/approve")]
    public async Task<ActionResult<MembershipResponse>> Approve(
        Guid messId,
        Guid memberId,
        MembershipDecisionRequest request,
        CancellationToken cancellationToken) =>
        Ok(await messService.ApproveAsync(User.GetUserId(), messId, memberId, request, cancellationToken));

    /// <summary>Rejects a pending application (Manager only). The note (reason) is required.</summary>
    [HttpPost("{messId:guid}/members/{memberId:guid}/reject")]
    public async Task<ActionResult<MembershipResponse>> Reject(
        Guid messId,
        Guid memberId,
        MembershipDecisionRequest request,
        CancellationToken cancellationToken) =>
        Ok(await messService.RejectAsync(User.GetUserId(), messId, memberId, request, cancellationToken));

    /// <summary>Confirms an approved member has moved in; they become Active (Manager only).</summary>
    [HttpPost("{messId:guid}/members/{memberId:guid}/activate")]
    public async Task<ActionResult<MembershipResponse>> Activate(
        Guid messId,
        Guid memberId,
        CancellationToken cancellationToken) =>
        Ok(await messService.ActivateAsync(User.GetUserId(), messId, memberId, cancellationToken));

    /// <summary>Sets a member's monthly room rent (Manager only).</summary>
    [HttpPut("{messId:guid}/members/{memberId:guid}/rent")]
    public async Task<ActionResult<MembershipResponse>> SetRent(
        Guid messId,
        Guid memberId,
        SetRentRequest request,
        CancellationToken cancellationToken) =>
        Ok(await messService.SetRentAsync(User.GetUserId(), messId, memberId, request, cancellationToken));
}
