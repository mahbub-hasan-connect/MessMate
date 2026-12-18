namespace MessMate.Domain.Entities;

/// <summary>
/// The personal information an applicant fills in (FR-REG-02).
/// Grouped into one object so methods do not need a long list of parameters.
/// </summary>
/// <param name="FullName">The person's full name.</param>
/// <param name="Phone">Mobile number.</param>
/// <param name="HomeAddress">Permanent home address.</param>
/// <param name="GuardianName">Name of a parent or guardian.</param>
/// <param name="GuardianPhone">Guardian's phone number.</param>
/// <param name="EmergencyContactName">Who to call in an emergency.</param>
/// <param name="EmergencyContactPhone">Emergency contact's phone number.</param>
/// <param name="Institution">University, college or workplace (required for new details; older profiles may have none).</param>
public sealed record MemberProfileDetails(
    string FullName,
    string Phone,
    string HomeAddress,
    string GuardianName,
    string GuardianPhone,
    string EmergencyContactName,
    string EmergencyContactPhone,
    string? Institution);
