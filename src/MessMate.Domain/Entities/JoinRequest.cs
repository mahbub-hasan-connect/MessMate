using MessMate.Domain.Common;

namespace MessMate.Domain.Entities;

/// <summary>Where a join request stands.</summary>
public enum JoinRequestStatus
{
    /// <summary>Waiting for the Manager.</summary>
    Pending = 0,

    /// <summary>The Manager let the person in.</summary>
    Approved = 1,

    /// <summary>The Manager turned the person down.</summary>
    Rejected = 2,
}

/// <summary>
/// Someone without the invite link or mess code asks the Manager to let them in.
/// </summary>
/// <remarks>
/// Kept apart from <see cref="MessMember"/>, so a request changes nothing in the mess: a person who
/// lived here before keeps their old membership (and its meals) untouched until the Manager approves.
/// </remarks>
public sealed class JoinRequest : BaseEntity
{
    /// <summary>Maximum length of the message to the Manager.</summary>
    public const int NoteMaxLength = 200;

    // Required by EF Core to rebuild the object from the database.
    private JoinRequest()
    {
    }

    /// <summary>The mess whose Manager decides.</summary>
    public Guid MessId { get; private set; }

    /// <summary>The login account of the person asking.</summary>
    public Guid UserId { get; private set; }

    /// <summary>Optional message to the Manager, e.g. who they know in the mess.</summary>
    public string? Note { get; private set; }

    /// <summary>The rules version the person accepted, or null when the mess had none.</summary>
    public int? AcceptedRulesVersion { get; private set; }

    /// <summary>Where the request stands.</summary>
    public JoinRequestStatus Status { get; private set; }

    /// <summary>When the person asked (UTC).</summary>
    public DateTime RequestedAtUtc { get; private set; }

    /// <summary>When the Manager decided (UTC), if they have.</summary>
    public DateTime? DecidedAtUtc { get; private set; }

    /// <summary>Creates a pending request. Called only by <see cref="Mess.RequestToJoin"/>, which checks the mess's rules.</summary>
    internal static JoinRequest Create(Guid messId, Guid userId, string? note, int? acceptedRulesVersion, DateTime nowUtc) => new()
    {
        MessId = messId,
        UserId = userId,
        Note = Guard.Optional(note, "Message", NoteMaxLength),
        AcceptedRulesVersion = acceptedRulesVersion,
        RequestedAtUtc = nowUtc,
    };

    /// <summary>Marks the request as approved. Called only by <see cref="Mess.Admit"/>.</summary>
    internal void Approve(DateTime nowUtc) => Decide(JoinRequestStatus.Approved, nowUtc);

    /// <summary>The Manager turns the request down.</summary>
    public void Reject(DateTime nowUtc) => Decide(JoinRequestStatus.Rejected, nowUtc);

    private void Decide(JoinRequestStatus status, DateTime nowUtc)
    {
        if (Status != JoinRequestStatus.Pending)
        {
            throw new DomainException("This join request has already been decided.");
        }

        Status = status;
        DecidedAtUtc = nowUtc;
    }
}
