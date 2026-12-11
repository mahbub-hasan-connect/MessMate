namespace MessMate.Domain.Enums;

/// <summary>Where a bazar entry is in the approval flow (FR-BAZ-08).</summary>
public enum BazarStatus
{
    /// <summary>Submitted; waiting for the Manager. Does not count in the meal rate yet.</summary>
    Pending = 0,

    /// <summary>The Manager approved it; it counts in the meal rate.</summary>
    Approved = 1,

    /// <summary>The Manager rejected it (with a reason); the buyer can fix and resubmit.</summary>
    Rejected = 2
}
