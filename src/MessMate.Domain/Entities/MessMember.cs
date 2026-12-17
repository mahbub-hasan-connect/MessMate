using MessMate.Domain.Common;
using MessMate.Domain.Enums;

namespace MessMate.Domain.Entities;

/// <summary>
/// A person's membership in one mess: their role, status, rent and room.
/// Links a login account (<see cref="UserId"/>) to a <see cref="Mess"/>.
/// </summary>
/// <remarks>
/// Status changes only through methods such as <see cref="Approve"/> and
/// <see cref="MarkAsLeft"/>. Each method checks the current status first, so an
/// invalid jump (for example Rejected → Active) is impossible.
/// </remarks>
public sealed class MessMember : BaseEntity
{
    /// <summary>Maximum length of a room or seat label.</summary>
    public const int RoomMaxLength = 20;

    /// <summary>Maximum length of the Manager's decision note.</summary>
    public const int DecisionNoteMaxLength = 500;

    private readonly List<RuleAcceptance> _ruleAcceptances = [];

    // Required by EF Core to rebuild the object from the database.
    private MessMember()
    {
    }

    /// <summary>The mess this membership belongs to.</summary>
    public Guid MessId { get; private set; }

    /// <summary>The login account of the person (ASP.NET Identity user id).</summary>
    public Guid UserId { get; private set; }

    /// <summary>Manager or regular member.</summary>
    public MemberRole Role { get; private set; }

    /// <summary>Where the person is in the membership lifecycle.</summary>
    public MembershipStatus Status { get; private set; }

    /// <summary>
    /// Monthly rent for this member. Rent can differ per room or seat (FR-FIN-05)
    /// and is private to the member and the Manager (FR-PRIV-01).
    /// </summary>
    public decimal MonthlyRent { get; private set; }

    /// <summary>
    /// A co-host helps the Manager with the daily work: they may enter bazar and change every
    /// member's meal counts, and nothing else (no deposits, bills, members or private data).
    /// </summary>
    public bool IsCoHost { get; private set; }

    /// <summary>Room or seat label, for example "3B".</summary>
    public string? RoomNumber { get; private set; }

    /// <summary>When the application was submitted (UTC).</summary>
    public DateTime AppliedAtUtc { get; private set; }

    /// <summary>When the person became Active (UTC).</summary>
    public DateTime? JoinedAtUtc { get; private set; }

    /// <summary>When the person left the mess (UTC).</summary>
    public DateTime? LeftAtUtc { get; private set; }

    /// <summary>The Manager who approved or rejected the application.</summary>
    public Guid? ReviewedByUserId { get; private set; }

    /// <summary>Optional note from the Manager, required when rejecting.</summary>
    public string? DecisionNote { get; private set; }

    /// <summary>Every rules version this member has accepted, newest last.</summary>
    public IReadOnlyCollection<RuleAcceptance> RuleAcceptances => _ruleAcceptances.AsReadOnly();

    /// <summary><c>true</c> when the member may use meals, bazar, chat and reports (FR-REG-09).</summary>
    public bool IsActive => Status == MembershipStatus.Active;

    /// <summary>
    /// Creates the membership of the person who creates the mess.
    /// They start as the Active Manager, because every mess needs exactly one (FR-PERM-01).
    /// </summary>
    internal static MessMember CreateFounder(Guid messId, Guid userId, DateTime nowUtc)
    {
        return new MessMember
        {
            MessId = messId,
            UserId = userId,
            Role = MemberRole.Manager,
            Status = MembershipStatus.Active,
            AppliedAtUtc = nowUtc,
            JoinedAtUtc = nowUtc
        };
    }

    /// <summary>Creates a new application waiting for the Manager's decision.</summary>
    internal static MessMember CreateApplicant(Guid messId, Guid userId, DateTime nowUtc)
    {
        return new MessMember
        {
            MessId = messId,
            UserId = userId,
            Role = MemberRole.Member,
            Status = MembershipStatus.Pending,
            AppliedAtUtc = nowUtc
        };
    }

    /// <summary>
    /// Lets a person who left, or was rejected, apply again.
    /// We reuse the same record so their past months stay linked to one membership.
    /// </summary>
    internal void Reapply(DateTime nowUtc)
    {
        if (Status is not (MembershipStatus.Left or MembershipStatus.Rejected))
        {
            throw new DomainException("You already have an open membership in this mess.");
        }

        Status = MembershipStatus.Pending;
        Role = MemberRole.Member;
        AppliedAtUtc = nowUtc;
        JoinedAtUtc = null;
        LeftAtUtc = null;
        ReviewedByUserId = null;
        DecisionNote = null;
    }

    /// <summary>Records that the member accepted a rules version (FR-REG-05, FR-REG-06).</summary>
    internal void AcceptRules(MessRules rules, DateTime nowUtc)
    {
        if (HasAccepted(rules))
        {
            return; // Accepting the same version twice changes nothing.
        }

        _ruleAcceptances.Add(RuleAcceptance.Create(Id, rules, nowUtc));
    }

    /// <summary>Checks whether this member has accepted the given rules version.</summary>
    public bool HasAccepted(MessRules rules) => _ruleAcceptances.Any(a => a.MessRulesId == rules.Id);

    /// <summary>The Manager accepts the application (Pending → Approved).</summary>
    /// <param name="managerUserId">The Manager making the decision, kept for the audit trail.</param>
    /// <param name="note">Optional note shown to the applicant.</param>
    public void Approve(Guid managerUserId, string? note = null)
    {
        EnsureStatus(MembershipStatus.Pending, "Only pending applications can be approved.");

        // Validate before changing anything, so a failed call leaves the member untouched.
        var validNote = Guard.Optional(note, "Decision note", DecisionNoteMaxLength);

        Status = MembershipStatus.Approved;
        ReviewedByUserId = managerUserId;
        DecisionNote = validNote;
    }

    /// <summary>The Manager declines the application (Pending → Rejected). A reason is required.</summary>
    public void Reject(Guid managerUserId, string reason)
    {
        EnsureStatus(MembershipStatus.Pending, "Only pending applications can be rejected.");

        // Validate before changing anything, so a failed call leaves the member untouched.
        var validReason = Guard.Required(reason, "Rejection reason", DecisionNoteMaxLength);

        Status = MembershipStatus.Rejected;
        ReviewedByUserId = managerUserId;
        DecisionNote = validReason;
    }

    /// <summary>The approved person moves in (Approved → Active).</summary>
    public void Activate(DateTime nowUtc)
    {
        EnsureStatus(MembershipStatus.Approved, "Only approved members can be activated.");

        Status = MembershipStatus.Active;
        JoinedAtUtc = nowUtc;
    }

    /// <summary>
    /// Makes a fresh applicant Active at once (Pending → Active). Used when a person joins with
    /// the mess's join code: the code is the Manager's invitation, so no separate review is needed.
    /// </summary>
    internal void ActivateOnJoin(DateTime nowUtc)
    {
        EnsureStatus(MembershipStatus.Pending, "Only a new applicant can join directly.");

        Status = MembershipStatus.Active;
        JoinedAtUtc = nowUtc;
    }

    /// <summary>The member moves out (Active → Left). Their history is kept.</summary>
    public void MarkAsLeft(DateTime nowUtc)
    {
        EnsureStatus(MembershipStatus.Active, "Only active members can leave.");

        // Why: a mess must never be left without a Manager (FR-PERM-01).
        if (Role == MemberRole.Manager)
        {
            throw new DomainException("Transfer the Manager role to another member before leaving.");
        }

        Status = MembershipStatus.Left;
        LeftAtUtc = nowUtc;
        IsCoHost = false;
    }

    /// <summary>Sets this member's monthly rent (FR-FIN-05).</summary>
    public void SetMonthlyRent(decimal amount)
    {
        MonthlyRent = Guard.NotNegative(amount, "Monthly rent");
    }

    /// <summary>Assigns a room or seat; pass <c>null</c> to clear it.</summary>
    public void AssignRoom(string? roomNumber)
    {
        RoomNumber = Guard.Optional(roomNumber, "Room number", RoomMaxLength);
    }

    /// <summary>Gives this member the Manager role. Called only by <see cref="Mess.TransferManagerRole"/>.</summary>
    internal void PromoteToManager()
    {
        Role = MemberRole.Manager;
        IsCoHost = false; // The Manager already has every right.
    }

    /// <summary>Makes this member a co-host or a plain member again. Called only by <see cref="Mess.SetCoHost"/>.</summary>
    internal void SetCoHost(bool isCoHost) => IsCoHost = isCoHost;

    /// <summary>Removes the Manager role. Called only by <see cref="Mess.TransferManagerRole"/>.</summary>
    internal void DemoteToMember() => Role = MemberRole.Member;

    private void EnsureStatus(MembershipStatus expected, string message)
    {
        if (Status != expected)
        {
            throw new DomainException(message);
        }
    }
}
