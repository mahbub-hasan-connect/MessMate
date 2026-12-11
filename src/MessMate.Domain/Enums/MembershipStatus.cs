namespace MessMate.Domain.Enums;

/// <summary>
/// Lifecycle of a person's membership in a mess (FR-REG-08).
/// Allowed flow: Pending → Approved → Active → Left, or Pending → Rejected.
/// </summary>
public enum MembershipStatus
{
    /// <summary>Application submitted; waiting for the Manager's decision.</summary>
    Pending = 0,

    /// <summary>Manager accepted the application; the person has not moved in yet.</summary>
    Approved = 1,

    /// <summary>Manager declined the application.</summary>
    Rejected = 2,

    /// <summary>Living in the mess; can use meals, bazar, chat and reports.</summary>
    Active = 3,

    /// <summary>No longer living in the mess; history is kept for past months.</summary>
    Left = 4
}
