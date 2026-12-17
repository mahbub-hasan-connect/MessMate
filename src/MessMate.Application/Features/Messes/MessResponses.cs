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
/// <c>HasAcceptedCurrentRules</c> is false after the Manager changed the rules, until the caller accepts them.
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
    bool HasAcceptedCurrentRules,
    MemberRole MyRole,
    bool IsCoHost,
    Guid MyMemberId);

/// <summary>What an applicant sees after entering a join code, before applying.</summary>
public sealed record JoinPreviewResponse(Guid MessId, string Name, RulesResponse? CurrentRules);

/// <summary>The result of joining (or leaving) a mess.</summary>
public sealed record MembershipResponse(Guid MemberId, Guid MessId, MembershipStatus Status);

/// <summary>An active member as seen by other members of the same mess (no private data).</summary>
public sealed record MemberResponse(
    Guid MemberId,
    string FullName,
    MemberRole Role,
    bool IsCoHost,
    string? RoomNumber,
    DateTime? JoinedAtUtc);

/// <summary>
/// Everything a member entered when registering, plus their membership, for the Manager only
/// (FR-PRIV-02). Never returned to other members.
/// </summary>
public sealed record MemberDetailsResponse(
    Guid MemberId,
    MemberRole Role,
    bool IsCoHost,
    MembershipStatus Status,
    DateTime? JoinedAtUtc,
    DateTime? LeftAtUtc,
    int? AcceptedRulesVersion,
    ProfileResponse? Profile);
