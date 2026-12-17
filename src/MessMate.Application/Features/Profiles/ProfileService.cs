using MessMate.Application.Common.Interfaces;
using MessMate.Domain.Common;
using MessMate.Domain.Entities;

namespace MessMate.Application.Features.Profiles;

/// <summary>
/// Orchestrates creating and updating member profiles. Thin on purpose — the
/// actual validation rules (required fields, phone format, max lengths) live on
/// the <see cref="MemberProfile"/> entity itself, not here.
/// </summary>
public sealed class ProfileService(IMemberProfileRepository repository)
{
    /// <summary>
    /// Creates the user's profile. Once it exists, changes go through the mess Manager
    /// (<see cref="ProfileChangeService"/>), so a member cannot quietly rewrite the details
    /// they registered with.
    /// </summary>
    /// <exception cref="DomainException">When the profile already exists or a field is invalid.</exception>
    /// <param name="userId">The signed-in user's id, taken from their access token.</param>
    /// <param name="request">The submitted details.</param>
    /// <param name="cancellationToken">Allows the caller to cancel the operation.</param>
    public async Task<ProfileResponse> SubmitAsync(
        Guid userId,
        SubmitProfileRequest request,
        CancellationToken cancellationToken = default)
    {
        var details = ToDetails(request);

        if (await repository.FindByUserIdAsync(userId, cancellationToken) is not null)
        {
            throw new DomainException("Your profile already exists. Ask your mess manager to approve changes from My profile.");
        }

        var profile = MemberProfile.Create(userId, details);
        repository.Add(profile);

        await repository.SaveChangesAsync(cancellationToken);

        return ProfileResponse.From(profile);
    }

    /// <summary>Checks every profile field without saving anything (used before creating an account).</summary>
    /// <exception cref="MessMate.Domain.Common.DomainException">When a field is missing or invalid.</exception>
    public static void Validate(SubmitProfileRequest request) => MemberProfile.Create(Guid.Empty, ToDetails(request));

    internal static MemberProfileDetails ToDetails(SubmitProfileRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);
        return new MemberProfileDetails(
            request.FullName,
            request.Phone,
            request.HomeAddress,
            request.GuardianName,
            request.GuardianPhone,
            request.EmergencyContactName,
            request.EmergencyContactPhone,
            request.Institution);
    }

    /// <summary>Looks up the user's profile, or null if they have not submitted one yet.</summary>
    /// <param name="userId">The signed-in user's id, taken from their access token.</param>
    /// <param name="cancellationToken">Allows the caller to cancel the operation.</param>
    public async Task<ProfileResponse?> GetByUserIdAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        var profile = await repository.FindByUserIdAsync(userId, cancellationToken);
        return profile is null ? null : ProfileResponse.From(profile);
    }
}
