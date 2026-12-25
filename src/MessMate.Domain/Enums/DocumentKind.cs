namespace MessMate.Domain.Enums;

/// <summary>The identity documents a member can upload to their personal info.</summary>
public enum DocumentKind
{
    /// <summary>National ID card.</summary>
    Nid = 1,

    /// <summary>Birth certificate.</summary>
    BirthCertificate = 2,

    /// <summary>Job (employee) ID card.</summary>
    JobIdCard = 3,

    /// <summary>Student ID card.</summary>
    StudentIdCard = 4
}
