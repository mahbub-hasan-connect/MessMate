using MessMate.Application.Common;
using MessMate.Application.Common.Exceptions;
using MessMate.Application.Common.Interfaces;
using MessMate.Application.Features.Profiles;
using MessMate.Domain.Common;
using MessMate.Domain.Entities;
using MessMate.Domain.Enums;

namespace MessMate.Application.Features.Messes;

/// <summary>
/// Use cases for creating a mess and managing who belongs to it:
/// create, publish rules, preview by join code, apply, review applications, list members.
/// </summary>
/// <remarks>
/// Split of responsibilities:
/// <list type="bullet">
/// <item>This service decides <b>who</b> may do something (Manager vs member vs outsider).</item>
/// <item>The <see cref="Mess"/> / <see cref="MessMember"/> entities decide <b>whether</b> it is
/// allowed by the business rules (status transitions, rules acceptance, one Manager).</item>
/// </list>
/// </remarks>
/// <param name="messRepository">Loads and saves the mess aggregate.</param>
/// <param name="profileRepository">Looks up applicant and member profiles.</param>
/// <param name="timeProvider">Current time; replaceable in tests.</param>
public sealed class MessService(
    IMessRepository messRepository,
    IMemberProfileRepository profileRepository,
    TimeProvider timeProvider)
{
    private DateTime NowUtc => timeProvider.GetUtcNow().UtcDateTime;

    // ---------------------------------------------------------------- Mess basics

    /// <summary>Creates a new mess. The caller becomes its active Manager.</summary>
    public async Task<MessDetailsResponse> CreateAsync(
        Guid userId,
        CreateMessRequest request,
        CancellationToken cancellationToken = default)
    {
        var mess = Mess.Create(request.Name, userId, NowUtc);

        messRepository.Add(mess);
        await messRepository.SaveChangesAsync(cancellationToken);

        return ToDetails(mess, mess.Manager!);
    }

    /// <summary>Every mess the caller belongs to or has applied to, with their role and status there.</summary>
    public async Task<IReadOnlyList<MessSummaryResponse>> GetMyMessesAsync(
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        var messes = await messRepository.FindByMemberUserIdAsync(userId, cancellationToken);

        return messes
            .Select(mess =>
            {
                var me = mess.Members.Single(m => m.UserId == userId);
                return new MessSummaryResponse(mess.Id, mess.Name, me.Role, me.Status);
            })
            .ToList();
    }

    /// <summary>Full details of a mess. Only its active members may see them.</summary>
    public async Task<MessDetailsResponse> GetDetailsAsync(
        Guid userId,
        Guid messId,
        CancellationToken cancellationToken = default)
    {
        var mess = await messRepository.GetRequiredAsync(messId, cancellationToken);
        var me = MessAccess.RequireActiveMember(mess, userId);

        return ToDetails(mess, me);
    }

    /// <summary>Publishes a new rules version (Manager only). Version numbers increase by 1.</summary>
    public async Task<RulesResponse> PublishRulesAsync(
        Guid userId,
        Guid messId,
        PublishRulesRequest request,
        CancellationToken cancellationToken = default)
    {
        var mess = await messRepository.GetRequiredAsync(messId, cancellationToken);
        MessAccess.RequireManager(mess, userId);

        var rules = mess.PublishRules(request.Content, NowUtc);
        await messRepository.SaveChangesAsync(cancellationToken);

        return RulesResponse.From(rules)!;
    }

    /// <summary>
    /// Changes the Manager-controlled settings: meal cut-off time, rent notice day,
    /// low-balance threshold and the optional auto meal count (Manager only).
    /// </summary>
    public async Task<MessDetailsResponse> UpdateSettingsAsync(
        Guid userId,
        Guid messId,
        UpdateMessSettingsRequest request,
        CancellationToken cancellationToken = default)
    {
        var mess = await messRepository.GetRequiredAsync(messId, cancellationToken);
        var manager = MessAccess.RequireManager(mess, userId);

        mess.UpdateSettings(
            request.MealCutoffTime, request.RentNoticeDay, request.LowBalanceThreshold, request.AutoMealsPerDay);
        await messRepository.SaveChangesAsync(cancellationToken);

        return ToDetails(mess, manager);
    }

    // ---------------------------------------------------------------- Joining

    /// <summary>
    /// Shows a mess's name and current rules to someone holding its join code,
    /// so they can read the rules before accepting them and applying.
    /// </summary>
    public async Task<JoinPreviewResponse> PreviewByJoinCodeAsync(
        string joinCode,
        CancellationToken cancellationToken = default)
    {
        var mess = await LoadByJoinCodeAsync(joinCode, cancellationToken);
        return new JoinPreviewResponse(mess.Id, mess.Name, RulesResponse.From(mess.CurrentRules));
    }

    /// <summary>
    /// Applies to join a mess (FR-REG-04/05). The caller must have submitted their
    /// profile first, because the Manager reviews it when deciding (FR-REG-02).
    /// </summary>
    public async Task<MembershipResponse> ApplyAsync(
        Guid userId,
        ApplyToJoinRequest request,
        CancellationToken cancellationToken = default)
    {
        var profile = await profileRepository.FindByUserIdAsync(userId, cancellationToken);
        if (profile is null)
        {
            throw new DomainException("Submit your personal profile before applying to a mess.");
        }

        var mess = await LoadByJoinCodeAsync(request.JoinCode, cancellationToken);
        var member = mess.ApplyToJoin(userId, request.AcceptedRulesVersion, NowUtc);

        await messRepository.SaveChangesAsync(cancellationToken);

        return new MembershipResponse(member.Id, mess.Id, member.Status);
    }

    // ---------------------------------------------------------------- Manager review

    /// <summary>
    /// Open applications (Pending) and approved people who have not moved in yet,
    /// with their full profiles — Manager only (FR-REG-07, FR-PRIV-02).
    /// </summary>
    public async Task<IReadOnlyList<ApplicationResponse>> GetApplicationsAsync(
        Guid userId,
        Guid messId,
        CancellationToken cancellationToken = default)
    {
        var mess = await messRepository.GetRequiredAsync(messId, cancellationToken);
        MessAccess.RequireManager(mess, userId);

        var applicants = mess.Members
            .Where(m => m.Status is MembershipStatus.Pending or MembershipStatus.Approved)
            .OrderBy(m => m.AppliedAtUtc)
            .ToList();

        var profiles = await LoadProfilesAsync(applicants, cancellationToken);

        return applicants
            .Select(m => new ApplicationResponse(
                m.Id,
                m.UserId,
                m.Status,
                m.AppliedAtUtc,
                profiles.TryGetValue(m.UserId, out var profile) ? ProfileResponse.From(profile) : null))
            .ToList();
    }

    /// <summary>Approves a pending application (Pending → Approved). Manager only.</summary>
    public Task<MembershipResponse> ApproveAsync(
        Guid userId,
        Guid messId,
        Guid memberId,
        MembershipDecisionRequest request,
        CancellationToken cancellationToken = default) =>
        DecideAsync(userId, messId, memberId, member => member.Approve(userId, request.Note), cancellationToken);

    /// <summary>Rejects a pending application with a reason (Pending → Rejected). Manager only.</summary>
    public Task<MembershipResponse> RejectAsync(
        Guid userId,
        Guid messId,
        Guid memberId,
        MembershipDecisionRequest request,
        CancellationToken cancellationToken = default) =>
        DecideAsync(userId, messId, memberId, member => member.Reject(userId, request.Note!), cancellationToken);

    /// <summary>
    /// Confirms an approved person has moved in (Approved → Active). From now on they
    /// can use meals, bazar, chat and reports (FR-REG-09). Manager only.
    /// </summary>
    public Task<MembershipResponse> ActivateAsync(
        Guid userId,
        Guid messId,
        Guid memberId,
        CancellationToken cancellationToken = default) =>
        DecideAsync(userId, messId, memberId, member => member.Activate(NowUtc), cancellationToken);

    /// <summary>
    /// Sets a member's fixed monthly room rent (Manager only). Rent is kept apart from
    /// the shared meal cost, so it never changes the meal rate.
    /// </summary>
    public Task<MembershipResponse> SetRentAsync(
        Guid userId,
        Guid messId,
        Guid memberId,
        SetRentRequest request,
        CancellationToken cancellationToken = default) =>
        DecideAsync(userId, messId, memberId, member => member.SetMonthlyRent(request.MonthlyRent), cancellationToken);

    // ---------------------------------------------------------------- Members

    /// <summary>
    /// Active members of the mess with their names, roles and rooms. Visible to every
    /// active member; contains no private data (no rent, address or guardian).
    /// </summary>
    public async Task<IReadOnlyList<MemberResponse>> GetMembersAsync(
        Guid userId,
        Guid messId,
        CancellationToken cancellationToken = default)
    {
        var mess = await messRepository.GetRequiredAsync(messId, cancellationToken);
        MessAccess.RequireActiveMember(mess, userId);

        var activeMembers = mess.Members
            .Where(m => m.IsActive)
            .OrderByDescending(m => m.Role) // Manager first
            .ThenBy(m => m.JoinedAtUtc)
            .ToList();

        var profiles = await LoadProfilesAsync(activeMembers, cancellationToken);

        return activeMembers
            .Select(m => new MemberResponse(
                m.Id,
                profiles.TryGetValue(m.UserId, out var profile) ? profile.FullName : "(profile not submitted)",
                m.Role,
                m.RoomNumber,
                m.JoinedAtUtc))
            .ToList();
    }

    // ---------------------------------------------------------------- Helpers

    /// <summary>Shared flow for approve / reject / activate: load, check Manager, apply, save.</summary>
    private async Task<MembershipResponse> DecideAsync(
        Guid userId,
        Guid messId,
        Guid memberId,
        Action<MessMember> decision,
        CancellationToken cancellationToken)
    {
        var mess = await messRepository.GetRequiredAsync(messId, cancellationToken);
        MessAccess.RequireManager(mess, userId);

        var member = mess.GetMember(memberId);
        decision(member);

        await messRepository.SaveChangesAsync(cancellationToken);

        return new MembershipResponse(member.Id, mess.Id, member.Status);
    }

    private async Task<Mess> LoadByJoinCodeAsync(string joinCode, CancellationToken cancellationToken) =>
        await messRepository.FindByJoinCodeAsync(joinCode.Trim().ToUpperInvariant(), cancellationToken)
        ?? throw new NotFoundException("No mess uses this join code. Check the code with your Manager.");

    private async Task<Dictionary<Guid, MemberProfile>> LoadProfilesAsync(
        IEnumerable<MessMember> members,
        CancellationToken cancellationToken)
    {
        var userIds = members.Select(m => m.UserId).ToList();
        var profiles = await profileRepository.FindByUserIdsAsync(userIds, cancellationToken);
        return profiles.ToDictionary(p => p.UserId);
    }

    private static MessDetailsResponse ToDetails(Mess mess, MessMember me) => new(
        mess.Id,
        mess.Name,
        me.Role == MemberRole.Manager ? mess.JoinCode : null,
        mess.MealCutoffTime,
        mess.RentNoticeDay,
        mess.LowBalanceThreshold,
        mess.AutoMealsPerDay,
        RulesResponse.From(mess.CurrentRules),
        me.Role,
        me.Id);
}
