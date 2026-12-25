using MessMate.Application.Features.Profiles;
using MessMate.Application.Common;
using MessMate.Application.Common.Exceptions;
using MessMate.Application.Common.Interfaces;
using MessMate.Domain.Common;
using MessMate.Domain.Entities;
using MessMate.Domain.Enums;

namespace MessMate.Application.Features.Messes;

/// <summary>
/// Use cases for creating a mess and managing who belongs to it:
/// create, publish rules, preview by join code, join, remove members, list members.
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

        // Every mess starts with the standard resident rules (version 1); new members accept
        // them as terms at sign-up and the Manager can publish a changed version later.
        mess.PublishRules(DefaultMessRules.Content, NowUtc);

        messRepository.Add(mess);
        await messRepository.SaveChangesAsync(cancellationToken);

        return MessDetailsResponse.From(mess, mess.Manager!);
    }

    /// <summary>Checks a new mess name with the same rules <see cref="Mess.Create"/> uses.</summary>
    /// <exception cref="DomainException">When the name is empty or too long.</exception>
    public static void ValidateNewMessName(string? name) => Mess.Create(name ?? string.Empty, Guid.Empty, DateTime.UnixEpoch);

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

        return MessDetailsResponse.From(mess, me);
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

        return MessDetailsResponse.From(mess, manager);
    }

    // ---------------------------------------------------------------- Joining

    /// <summary>
    /// Shows a mess's name, Manager and current rules to someone holding its join code,
    /// so they can read the rules before accepting them and applying.
    /// </summary>
    public async Task<JoinPreviewResponse> PreviewByJoinCodeAsync(
        string joinCode,
        CancellationToken cancellationToken = default)
    {
        var mess = await LoadByJoinCodeAsync(joinCode, cancellationToken);
        var managerId = mess.Manager!.UserId;
        var names = await profileRepository.GetNamesAsync([managerId], cancellationToken);
        return JoinPreviewResponse.From(mess, names[managerId]);
    }

    /// <summary>
    /// Joins a mess with its join code (FR-REG-04/05). The caller must have a profile and must
    /// accept the current rules version; they become an Active member at once, because the join
    /// code is the Manager's invitation. The Manager can remove a member later.
    /// </summary>
    public async Task<MembershipResponse> JoinAsync(
        Guid userId,
        JoinMessRequest request,
        CancellationToken cancellationToken = default)
    {
        var profile = await profileRepository.FindByUserIdAsync(userId, cancellationToken);
        if (profile is null)
        {
            throw new DomainException("Submit your personal profile before joining a mess.");
        }

        var mess = await LoadByJoinCodeAsync(request.JoinCode, cancellationToken);
        var member = mess.JoinWithCode(userId, request.AcceptedRulesVersion, NowUtc);

        // They got the code after asking: the open (or declined) request has no use any more.
        if (await messRepository.FindLatestJoinRequestAsync(userId, cancellationToken) is { } asked
            && asked.Status != JoinRequestStatus.Approved)
        {
            messRepository.RemoveJoinRequest(asked);
        }

        await messRepository.SaveChangesAsync(cancellationToken);

        return new MembershipResponse(member.Id, mess.Id, member.Status);
    }

    /// <summary>
    /// Checks a join code and accepted rules version without joining, so sign-up can fail
    /// early (before an account is created) when the code is wrong or the rules changed.
    /// </summary>
    public async Task EnsureCanJoinAsync(string joinCode, int? acceptedRulesVersion, CancellationToken cancellationToken = default)
    {
        var mess = await LoadByJoinCodeAsync(joinCode, cancellationToken);
        if (mess.CurrentRules is { } rules && rules.Version != acceptedRulesVersion)
        {
            throw new DomainException("You must accept the current mess rules before joining.");
        }
    }

    /// <summary>The caller accepts the current rules version after the Manager changed it (FR-REG-10).</summary>
    public async Task<MessDetailsResponse> AcceptCurrentRulesAsync(
        Guid userId,
        Guid messId,
        CancellationToken cancellationToken = default)
    {
        var mess = await messRepository.GetRequiredAsync(messId, cancellationToken);
        var me = MessAccess.RequireActiveMember(mess, userId);

        mess.AcceptCurrentRules(me.Id, NowUtc);
        await messRepository.SaveChangesAsync(cancellationToken);

        return MessDetailsResponse.From(mess, me);
    }

    /// <summary>
    /// Removes a member from the mess (Active → Left); their history is kept (Manager only).
    /// Because anyone with the join code can join, this is how the Manager undoes a wrong join.
    /// </summary>
    public async Task<MembershipResponse> RemoveMemberAsync(
        Guid userId,
        Guid messId,
        Guid memberId,
        CancellationToken cancellationToken = default)
    {
        var mess = await messRepository.GetRequiredAsync(messId, cancellationToken);
        MessAccess.RequireManager(mess, userId);

        var member = mess.GetMember(memberId);
        member.MarkAsLeft(NowUtc);

        await messRepository.SaveChangesAsync(cancellationToken);
        return new MembershipResponse(member.Id, mess.Id, member.Status);
    }

    /// <summary>
    /// Makes a member a co-host, who may enter bazar and every member's meals but nothing else,
    /// or takes the role back (Manager only). Several members can be co-hosts.
    /// </summary>
    public async Task<MemberResponse> SetCoHostAsync(
        Guid userId,
        Guid messId,
        Guid memberId,
        SetCoHostRequest request,
        CancellationToken cancellationToken = default)
    {
        var mess = await messRepository.GetRequiredAsync(messId, cancellationToken);
        MessAccess.RequireManager(mess, userId);

        mess.SetCoHost(memberId, request.IsCoHost);
        await messRepository.SaveChangesAsync(cancellationToken);

        var member = mess.GetMember(memberId);
        var name = (await profileRepository.GetNamesAsync([member.UserId], cancellationToken))[member.UserId];
        return new MemberResponse(member.Id, name, member.Role, member.IsCoHost, member.RoomNumber, member.JoinedAtUtc);
    }

    /// <summary>Replaces the join code, so an old shared code stops working (Manager only).</summary>
    public async Task<MessDetailsResponse> RegenerateJoinCodeAsync(
        Guid userId,
        Guid messId,
        CancellationToken cancellationToken = default)
    {
        var mess = await messRepository.GetRequiredAsync(messId, cancellationToken);
        var manager = MessAccess.RequireManager(mess, userId);

        mess.RegenerateJoinCode();
        await messRepository.SaveChangesAsync(cancellationToken);

        return MessDetailsResponse.From(mess, manager);
    }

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
                m.IsCoHost,
                m.RoomNumber,
                m.JoinedAtUtc))
            .ToList();
    }

    /// <summary>
    /// A member's full registration details (phone, address, guardian, emergency contact, ...)
    /// and membership. Manager only: other members never see personal details (FR-PRIV-02).
    /// </summary>
    public async Task<MemberDetailsResponse> GetMemberDetailsAsync(
        Guid userId,
        Guid messId,
        Guid memberId,
        CancellationToken cancellationToken = default)
    {
        var mess = await messRepository.GetRequiredAsync(messId, cancellationToken);
        MessAccess.RequireManager(mess, userId);

        var member = mess.GetMember(memberId);
        var profile = await profileRepository.FindByUserIdAsync(member.UserId, cancellationToken);

        return new MemberDetailsResponse(
            member.Id,
            member.Role,
            member.IsCoHost,
            member.Status,
            member.JoinedAtUtc,
            member.LeftAtUtc,
            member.RuleAcceptances.MaxBy(a => a.RulesVersion)?.RulesVersion,
            profile is null ? null : ProfileResponse.From(profile));
    }

    // ---------------------------------------------------------------- Helpers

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
}
