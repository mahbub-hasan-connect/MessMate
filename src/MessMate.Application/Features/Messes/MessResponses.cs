using MessMate.Application.Features.Profiles;
using MessMate.Domain.Entities;
using MessMate.Domain.Enums;

namespace MessMate.Application.Features.Messes;

// Response shapes for the mess endpoints. Each one exposes only what its audience
// may see — e.g. the join code and applicant profiles are Manager-only.

/// <summary>One published rules version.</summary>
public sealed record RulesResponse(int Version, string Content, DateTime EffectiveFromUtc)
{
    /// <summary>Maps a Domain rules version, or returns null when none is published.</summary>
    internal static RulesResponse? From(MessRules? rules) =>
        rules is null ? null : new(rules.Version, rules.Content, rules.EffectiveFromUtc);
}

/// <summary>A mess in the caller's "my messes" list, with the caller's own role and status there.</summary>
public sealed record MessSummaryResponse(
    Guid MessId,
    string Name,
    MemberRole MyRole,
    MembershipStatus MyStatus);

/// <summary>
/// Full details of a mess, as seen by one of its active members.
/// <c>JoinCode</c> is filled in for the Manager only (so members cannot invite people); null for others.
/// <c>MyMemberId</c> is the caller's own membership id in this mess.
/// </summary>
public sealed record MessDetailsResponse(
    Guid MessId,
    string Name,
    string? JoinCode,
    TimeOnly MealCutoffTime,
    int RentNoticeDay,
    decimal LowBalanceThreshold,
    int AutoMealsPerDay,
    RulesResponse? CurrentRules,
    MemberRole MyRole,
    Guid MyMemberId);

/// <summary>What an applicant sees after entering a join code, before applying.</summary>
public sealed record JoinPreviewResponse(Guid MessId, string Name, RulesResponse? CurrentRules);

/// <summary>The result of applying to join a mess.</summary>
public sealed record MembershipResponse(Guid MemberId, Guid MessId, MembershipStatus Status);

/// <summary>
/// An application as seen by the Manager, including the applicant's profile.
/// <c>Profile</c> is null only if the applicant's profile was somehow removed.
/// </summary>
public sealed record ApplicationResponse(
    Guid MemberId,
    Guid UserId,
    MembershipStatus Status,
    DateTime AppliedAtUtc,
    ProfileResponse? Profile);

/// <summary>An active member as seen by other members of the same mess (no private data).</summary>
public sealed record MemberResponse(
    Guid MemberId,
    string FullName,
    MemberRole Role,
    string? RoomNumber,
    DateTime? JoinedAtUtc);
