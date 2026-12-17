using MessMate.Domain.Common;

namespace MessMate.Domain.Entities;

/// <summary>Where a profile change request stands.</summary>
public enum ProfileChangeStatus
{
    /// <summary>Waiting for the Manager.</summary>
    Pending = 0,

    /// <summary>The Manager accepted it and the profile was updated.</summary>
    Approved = 1,

    /// <summary>The Manager turned it down; the profile is unchanged.</summary>
    Rejected = 2,
}

/// <summary>
/// A member's request to change their registered personal details. Members cannot edit their
/// own profile directly once they live in a mess: the Manager checks and approves the change
/// first (for example a new phone number or guardian). One pending request per member per mess.
/// </summary>
public sealed class ProfileChangeRequest : BaseEntity
{
    // Required by EF Core to rebuild the object from the database.
    private ProfileChangeRequest()
    {
    }

    /// <summary>The mess whose Manager decides.</summary>
    public Guid MessId { get; private set; }

    /// <summary>The member asking for the change.</summary>
    public Guid MessMemberId { get; private set; }

    /// <summary>The login account whose profile would change.</summary>
    public Guid UserId { get; private set; }

    /// <summary>The requested full name.</summary>
    public string FullName { get; private set; } = string.Empty;

    /// <summary>The requested phone number.</summary>
    public string Phone { get; private set; } = string.Empty;

    /// <summary>The requested home address.</summary>
    public string HomeAddress { get; private set; } = string.Empty;

    /// <summary>The requested guardian name.</summary>
    public string GuardianName { get; private set; } = string.Empty;

    /// <summary>The requested guardian phone number.</summary>
    public string GuardianPhone { get; private set; } = string.Empty;

    /// <summary>The requested emergency contact name.</summary>
    public string EmergencyContactName { get; private set; } = string.Empty;

    /// <summary>The requested emergency contact phone number.</summary>
    public string EmergencyContactPhone { get; private set; } = string.Empty;

    /// <summary>The requested institution, if any.</summary>
    public string? Institution { get; private set; }

    /// <summary>Where the request stands.</summary>
    public ProfileChangeStatus Status { get; private set; }

    /// <summary>When the member asked (UTC).</summary>
    public DateTime RequestedAtUtc { get; private set; }

    /// <summary>When the Manager decided (UTC), if they have.</summary>
    public DateTime? DecidedAtUtc { get; private set; }

    /// <summary>The requested details, as one value.</summary>
    public MemberProfileDetails Details => new(
        FullName, Phone, HomeAddress, GuardianName, GuardianPhone, EmergencyContactName, EmergencyContactPhone, Institution);

    /// <summary>Creates a pending request after checking every field the same way a profile does.</summary>
    public static ProfileChangeRequest Create(Guid messId, Guid messMemberId, Guid userId, MemberProfileDetails details, DateTime nowUtc)
    {
        var request = new ProfileChangeRequest { MessId = messId, MessMemberId = messMemberId, UserId = userId };
        request.Replace(details, nowUtc);
        return request;
    }

    /// <summary>Replaces the requested details of a still-pending request (the member changed their mind).</summary>
    public void Replace(MemberProfileDetails details, DateTime nowUtc)
    {
        EnsurePending();

        // Validate with the profile's own rules so the request can always be applied later.
        var valid = MemberProfile.Create(UserId, details);
        FullName = valid.FullName;
        Phone = valid.Phone;
        HomeAddress = valid.HomeAddress;
        GuardianName = valid.GuardianName;
        GuardianPhone = valid.GuardianPhone;
        EmergencyContactName = valid.EmergencyContactName;
        EmergencyContactPhone = valid.EmergencyContactPhone;
        Institution = valid.Institution;
        RequestedAtUtc = nowUtc;
    }

    /// <summary>Accepts the request and copies the new details into the profile.</summary>
    public void Approve(MemberProfile profile, DateTime nowUtc)
    {
        ArgumentNullException.ThrowIfNull(profile);
        EnsurePending();
        if (profile.UserId != UserId)
        {
            throw new DomainException("This request belongs to another person's profile.");
        }

        profile.Update(Details);
        Status = ProfileChangeStatus.Approved;
        DecidedAtUtc = nowUtc;
    }

    /// <summary>Turns the request down; the profile stays as it is.</summary>
    public void Reject(DateTime nowUtc)
    {
        EnsurePending();
        Status = ProfileChangeStatus.Rejected;
        DecidedAtUtc = nowUtc;
    }

    private void EnsurePending()
    {
        if (Status != ProfileChangeStatus.Pending)
        {
            throw new DomainException("This change request has already been decided.");
        }
    }
}
