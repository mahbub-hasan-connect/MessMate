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
    bool AcceptsJoinRequests,
    TimeOnly MealCutoffTime,
    int RentNoticeDay,
    decimal LowBalanceThreshold,
    int AutoMealsPerDay,
    RulesResponse? CurrentRules,
    bool HasAcceptedCurrentRules,
    MemberRole MyRole,
    bool IsCoHost,
    Guid MyMemberId)
{
    /// <summary>The mess as one of its active members may see it.</summary>
    internal static MessDetailsResponse From(Mess mess, MessMember me) => new(
        mess.Id,
        mess.Name,
        me.Role == MemberRole.Manager ? mess.JoinCode : null,
        mess.AcceptsJoinRequests,
        mess.MealCutoffTime,
        mess.RentNoticeDay,
        mess.LowBalanceThreshold,
        mess.AutoMealsPerDay,
        RulesResponse.From(mess.CurrentRules),
        mess.CurrentRules is null || me.HasAccepted(mess.CurrentRules),
        me.Role,
        me.IsCoHost,
        me.Id);
}

/// <summary>
/// What an outsider sees of a mess before joining or asking: its name, its Manager's name and the
/// rules. Never its members or accounts.
/// </summary>
public sealed record JoinPreviewResponse(Guid MessId, string Name, string ManagerName, RulesResponse? CurrentRules)
{
    /// <summary>Copies a Domain mess into the response shape.</summary>
    internal static JoinPreviewResponse From(Mess mess, string managerName) =>
        new(mess.Id, mess.Name, managerName, RulesResponse.From(mess.CurrentRules));
}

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
