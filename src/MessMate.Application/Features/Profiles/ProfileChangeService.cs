using MessMate.Application.Common;
using MessMate.Application.Common.Exceptions;
using MessMate.Application.Common.Interfaces;
using MessMate.Domain.Common;
using MessMate.Domain.Entities;
using MessMate.Domain.Enums;

namespace MessMate.Application.Features.Profiles;

/// <summary>
/// Changing personal details after joining a mess. A member asks; the Manager sees the current
/// and requested details side by side and approves or rejects. The Manager's own change needs
/// nobody's approval and is applied at once.
/// </summary>
public sealed class ProfileChangeService(
    IMessRepository messRepository,
    IMemberProfileRepository profileRepository,
    TimeProvider timeProvider)
{
    private DateTime NowUtc => timeProvider.GetUtcNow().UtcDateTime;

    /// <summary>The caller's profile and their pending change request in this mess.</summary>
    public async Task<MyProfileResponse> GetMineAsync(Guid userId, Guid messId, CancellationToken cancellationToken = default)
    {
        var mess = await messRepository.GetRequiredAsync(messId, cancellationToken);
        var me = MessAccess.RequireActiveMember(mess, userId);

        var profile = await profileRepository.FindByUserIdAsync(userId, cancellationToken);
        var pending = await profileRepository.FindPendingChangeAsync(me.Id, cancellationToken);
        return new MyProfileResponse(
            profile is null ? null : ProfileResponse.From(profile),
            pending is null ? null : ToResponse(pending, profile));
    }

    /// <summary>
    /// Asks to change the caller's details. A member's request waits for the Manager (a second
    /// request replaces the first); the Manager's own change is applied directly.
    /// </summary>
    /// <exception cref="DomainException">When a field is missing or invalid.</exception>
    public async Task<ProfileChangeResult> RequestAsync(
        Guid userId,
        Guid messId,
        SubmitProfileRequest request,
        CancellationToken cancellationToken = default)
    {
        var mess = await messRepository.GetRequiredAsync(messId, cancellationToken);
        var me = MessAccess.RequireActiveMember(mess, userId);
        var details = ProfileService.ToDetails(request);
        var profile = await profileRepository.FindByUserIdAsync(userId, cancellationToken);

        if (me.Role == MemberRole.Manager || profile is null)
        {
            // The Manager approves changes, so their own needs no approval. Someone without any
            // profile yet is filling it in for the first time, which is not a change.
            if (profile is null)
            {
                profile = MemberProfile.Create(userId, details);
                profileRepository.Add(profile);
            }
            else
            {
                profile.Update(details);
            }

            await profileRepository.SaveChangesAsync(cancellationToken);
            return new ProfileChangeResult(true, ProfileResponse.From(profile), null);
        }

        var pending = await profileRepository.FindPendingChangeAsync(me.Id, cancellationToken);
        if (pending is null)
        {
            pending = ProfileChangeRequest.Create(messId, me.Id, userId, details, NowUtc);
            profileRepository.AddChange(pending);
        }
        else
        {
            pending.Replace(details, NowUtc);
        }

        await profileRepository.SaveChangesAsync(cancellationToken);
        return new ProfileChangeResult(false, ProfileResponse.From(profile), ToResponse(pending, profile));
    }

    /// <summary>Every change request waiting for a decision (Manager only).</summary>
    public async Task<IReadOnlyList<ProfileChangeResponse>> ListPendingAsync(
        Guid userId,
        Guid messId,
        CancellationToken cancellationToken = default)
    {
        var mess = await messRepository.GetRequiredAsync(messId, cancellationToken);
        MessAccess.RequireManager(mess, userId);

        var pending = await profileRepository.ListPendingChangesAsync(messId, cancellationToken);
        var profiles = (await profileRepository.FindByUserIdsAsync(pending.Select(p => p.UserId).ToList(), cancellationToken))
            .ToDictionary(p => p.UserId);
        return pending.Select(p => ToResponse(p, profiles.GetValueOrDefault(p.UserId))).ToList();
    }

    /// <summary>Approves (the profile is updated) or rejects (nothing changes) a request. Manager only.</summary>
    public async Task<ProfileChangeResponse> DecideAsync(
        Guid userId,
        Guid messId,
        Guid requestId,
        bool approve,
        CancellationToken cancellationToken = default)
    {
        var mess = await messRepository.GetRequiredAsync(messId, cancellationToken);
        MessAccess.RequireManager(mess, userId);

        var change = await profileRepository.FindChangeAsync(messId, requestId, cancellationToken)
            ?? throw new NotFoundException("Profile change request not found.");
        var profile = await profileRepository.FindByUserIdAsync(change.UserId, cancellationToken)
            ?? throw new NotFoundException("Profile not found.");

        // Snapshot before approving, so the answer still shows what was replaced.
        var before = ProfileResponse.From(profile);
        if (approve)
        {
            change.Approve(profile, NowUtc);
        }
        else
        {
            change.Reject(NowUtc);
        }

        await profileRepository.SaveChangesAsync(cancellationToken);
        return new ProfileChangeResponse(
            change.Id, change.MessMemberId, change.Status, change.RequestedAtUtc, before, ToRequested(change));
    }

    private static ProfileChangeResponse ToResponse(ProfileChangeRequest change, MemberProfile? current) => new(
        change.Id,
        change.MessMemberId,
        change.Status,
        change.RequestedAtUtc,
        current is null ? null : ProfileResponse.From(current),
        ToRequested(change));

    private static ProfileResponse ToRequested(ProfileChangeRequest change) => new(
        change.UserId,
        change.FullName,
        change.Phone,
        change.HomeAddress,
        change.GuardianName,
        change.GuardianPhone,
        change.EmergencyContactName,
        change.EmergencyContactPhone,
        change.Institution);
}
