using MessMate.Domain.Common;

namespace MessMate.Domain.Entities;

/// <summary>
/// Personal information about a user, submitted when applying to a mess (FR-REG-02).
/// </summary>
/// <remarks>
/// Privacy: address, guardian details and the ID document are visible only to the
/// person and their Manager (FR-PRIV-02, NFR-06). This is enforced in the
/// Application layer; this class only stores and validates the data.
/// </remarks>
public sealed class MemberProfile : BaseEntity
{
    /// <summary>Maximum length of a person's name.</summary>
    public const int NameMaxLength = 100;

    /// <summary>Maximum length of an address.</summary>
    public const int AddressMaxLength = 300;

    /// <summary>Maximum length of an institution name.</summary>
    public const int InstitutionMaxLength = 150;

    /// <summary>Maximum length of a stored file path.</summary>
    public const int FilePathMaxLength = 260;

    // Required by EF Core to rebuild the object from the database.
    private MemberProfile()
    {
    }

    /// <summary>The login account this profile belongs to (one profile per user).</summary>
    public Guid UserId { get; private set; }

    /// <summary>Full name.</summary>
    public string FullName { get; private set; } = string.Empty;

    /// <summary>Mobile number.</summary>
    public string Phone { get; private set; } = string.Empty;

    /// <summary>Permanent home address. Private.</summary>
    public string HomeAddress { get; private set; } = string.Empty;

    /// <summary>Parent or guardian name. Private.</summary>
    public string GuardianName { get; private set; } = string.Empty;

    /// <summary>Guardian phone number. Private.</summary>
    public string GuardianPhone { get; private set; } = string.Empty;

    /// <summary>Emergency contact name.</summary>
    public string EmergencyContactName { get; private set; } = string.Empty;

    /// <summary>Emergency contact phone number.</summary>
    public string EmergencyContactPhone { get; private set; } = string.Empty;

    /// <summary>University, college or workplace. Required since 2026-12-18; profiles made earlier may have none.</summary>
    public string? Institution { get; private set; }

    /// <summary>Path of the uploaded profile photo, stored outside the public web folder.</summary>
    public string? PhotoPath { get; private set; }

    /// <summary>Path of the uploaded NID or student ID. Visible to the Manager only (FR-REG-03).</summary>
    public string? IdDocumentPath { get; private set; }

    /// <summary>Creates a profile for a user.</summary>
    public static MemberProfile Create(Guid userId, MemberProfileDetails details)
    {
        var profile = new MemberProfile { UserId = userId };
        profile.Update(details);
        return profile;
    }

    /// <summary>Replaces the personal details after validating every field.</summary>
    public void Update(MemberProfileDetails details)
    {
        ArgumentNullException.ThrowIfNull(details);

        // Validate every field first; only then overwrite, so a bad value
        // never leaves the profile half-updated.
        var fullName = Guard.Required(details.FullName, "Full name", NameMaxLength);
        var phone = Guard.Phone(details.Phone, "Phone");
        var homeAddress = Guard.Required(details.HomeAddress, "Home address", AddressMaxLength);
        var guardianName = Guard.Required(details.GuardianName, "Guardian name", NameMaxLength);
        var guardianPhone = Guard.Phone(details.GuardianPhone, "Guardian phone");
        var emergencyName = Guard.Required(details.EmergencyContactName, "Emergency contact name", NameMaxLength);
        var emergencyPhone = Guard.Phone(details.EmergencyContactPhone, "Emergency contact phone");
        var institution = Guard.Required(details.Institution, "Institution / office", InstitutionMaxLength);
        EnsureNotOwnPhone(phone, guardianPhone, "Guardian phone");
        EnsureNotOwnPhone(phone, emergencyPhone, "Emergency contact phone");

        FullName = fullName;
        Phone = phone;
        HomeAddress = homeAddress;
        GuardianName = guardianName;
        GuardianPhone = guardianPhone;
        EmergencyContactName = emergencyName;
        EmergencyContactPhone = emergencyPhone;
        Institution = institution;
    }

    /// <summary>
    /// In an emergency the mess must reach someone else, so the member's own number is refused here.
    /// The guardian and the emergency contact may share a number: they are often the same person.
    /// </summary>
    private static void EnsureNotOwnPhone(string ownPhone, string contactPhone, string fieldName)
    {
        if (contactPhone == ownPhone)
        {
            throw new DomainException($"{fieldName} cannot be the member's own phone number. Give another person's number.");
        }
    }

    /// <summary>Stores the location of a newly uploaded profile photo.</summary>
    public void SetPhoto(string? photoPath)
    {
        PhotoPath = Guard.Optional(photoPath, "Photo path", FilePathMaxLength);
    }

    /// <summary>Stores the location of a newly uploaded ID document.</summary>
    public void SetIdDocument(string? documentPath)
    {
        IdDocumentPath = Guard.Optional(documentPath, "ID document path", FilePathMaxLength);
    }
}
