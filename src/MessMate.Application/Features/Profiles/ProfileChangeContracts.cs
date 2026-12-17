using MessMate.Domain.Entities;

namespace MessMate.Application.Features.Profiles;

/// <summary>A profile change request: who asked, what they have now and what they want instead.</summary>
public sealed record ProfileChangeResponse(
    Guid RequestId,
    Guid MemberId,
    ProfileChangeStatus Status,
    DateTime RequestedAtUtc,
    ProfileResponse? Current,
    ProfileResponse Requested);

/// <summary>The signed-in member's profile in a mess, plus their change request still waiting for the Manager.</summary>
public sealed record MyProfileResponse(ProfileResponse? Profile, ProfileChangeResponse? PendingChange);

/// <summary>
/// The result of asking to change a profile. The Manager's own change is applied at once
/// (<c>Applied</c> true); a member's change waits for the Manager (<c>PendingChange</c>).
/// </summary>
public sealed record ProfileChangeResult(bool Applied, ProfileResponse? Profile, ProfileChangeResponse? PendingChange);
