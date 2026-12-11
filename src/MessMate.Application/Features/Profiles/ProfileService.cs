using MessMate.Application.Common.Interfaces;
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
    /// Creates the user's profile if none exists yet, otherwise updates the
    /// existing one — a member can correct their details any time before
    /// (or after) the Manager reviews their application.
    /// </summary>
    /// <param name="userId">The signed-in user's id, taken from their access token.</param>
    /// <param name="request">The submitted details.</param>
    /// <param name="cancellationToken">Allows the caller to cancel the operation.</param>
    public async Task<ProfileResponse> SubmitAsync(
        Guid userId,
        SubmitProfileRequest request,
        CancellationToken cancellationToken = default)
    {
        var details = new MemberProfileDetails(
            request.FullName,
            request.Phone,
            request.HomeAddress,
            request.GuardianName,
            request.GuardianPhone,
            request.EmergencyContactName,
            request.EmergencyContactPhone,
            request.Institution);

        var profile = await repository.FindByUserIdAsync(userId, cancellationToken);
        if (profile is null)
        {
            profile = MemberProfile.Create(userId, details);
            repository.Add(profile);
        }
        else
        {
            profile.Update(details);
        }

        await repository.SaveChangesAsync(cancellationToken);

        return ProfileResponse.From(profile);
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
