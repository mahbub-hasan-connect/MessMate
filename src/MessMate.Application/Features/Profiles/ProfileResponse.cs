using MessMate.Domain.Entities;

namespace MessMate.Application.Features.Profiles;

/// <summary>A user's personal profile, as returned by the API.</summary>
/// <remarks>
/// Contains private fields (home address, guardian). Only return it to the profile's
/// owner or to their mess Manager (FR-PRIV-02).
/// </remarks>
public sealed record ProfileResponse(
    Guid UserId,
    string FullName,
    string Phone,
    string HomeAddress,
    string GuardianName,
    string GuardianPhone,
    string EmergencyContactName,
    string EmergencyContactPhone,
    string? Institution)
{
    /// <summary>Copies a Domain profile into the response shape (one place, reused everywhere).</summary>
    internal static ProfileResponse From(MemberProfile profile) => new(
        profile.UserId,
        profile.FullName,
        profile.Phone,
        profile.HomeAddress,
        profile.GuardianName,
        profile.GuardianPhone,
        profile.EmergencyContactName,
        profile.EmergencyContactPhone,
        profile.Institution);
}
