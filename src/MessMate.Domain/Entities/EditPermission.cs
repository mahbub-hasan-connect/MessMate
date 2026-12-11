using MessMate.Domain.Common;
using MessMate.Domain.Enums;

namespace MessMate.Domain.Entities;

/// <summary>
/// A member's request for — and the Manager's decision on — the right to edit one area
/// (meals, bazar or utility) beyond what members can do by default (FR-PERM-03).
/// </summary>
/// <remarks>Lifecycle: Requested → Granted (optionally until an expiry) → Revoked, or Requested → Rejected.</remarks>
public sealed class EditPermission : BaseEntity
{
    /// <summary>Maximum length of the member's reason and the Manager's note.</summary>
    public const int TextMaxLength = 500;

    // Required by EF Core to rebuild the object from the database.
    private EditPermission()
    {
    }

    /// <summary>The mess, stored here too so all of a mess's permissions load in one query.</summary>
    public Guid MessId { get; private set; }

    /// <summary>The member asking for the permission.</summary>
    public Guid MessMemberId { get; private set; }

    /// <summary>Which area the permission covers.</summary>
    public PermissionArea Area { get; private set; }

    /// <summary>Current state of the request.</summary>
    public PermissionStatus Status { get; private set; }

    /// <summary>Why the member needs it, for example "Fix last week's guest meals".</summary>
    public string Reason { get; private set; } = string.Empty;

    /// <summary>When the member asked (UTC).</summary>
    public DateTime RequestedAtUtc { get; private set; }

    /// <summary>The Manager who granted or rejected it.</summary>
    public Guid? DecidedByUserId { get; private set; }

    /// <summary>When the Manager decided (UTC).</summary>
    public DateTime? DecidedAtUtc { get; private set; }

    /// <summary>Optional note from the Manager (for example why it was rejected).</summary>
    public string? DecisionNote { get; private set; }

    /// <summary>When a granted permission stops working on its own (UTC); null means no expiry.</summary>
    public DateTime? ExpiresAtUtc { get; private set; }

    /// <summary>When the Manager took the permission back (UTC).</summary>
    public DateTime? RevokedAtUtc { get; private set; }

    /// <summary>A member asks for edit rights to an area.</summary>
    public static EditPermission Request(Guid messId, Guid messMemberId, PermissionArea area, string reason, DateTime nowUtc)
    {
        if (!Enum.IsDefined(area))
        {
            throw new DomainException("Unknown permission area.");
        }

        return new EditPermission
        {
            MessId = messId,
            MessMemberId = messMemberId,
            Area = area,
            Status = PermissionStatus.Requested,
            Reason = Guard.Required(reason, "Reason", TextMaxLength),
            RequestedAtUtc = nowUtc
        };
    }

    /// <summary>
    /// True when the permission currently lets the member edit: granted, not revoked, not expired.
    /// </summary>
    public bool IsActive(DateTime nowUtc) =>
        Status == PermissionStatus.Granted && (ExpiresAtUtc is null || nowUtc < ExpiresAtUtc);

    /// <summary>True while the request is waiting for a decision or the permission is still active.</summary>
    public bool IsOpen(DateTime nowUtc) => Status == PermissionStatus.Requested || IsActive(nowUtc);

    /// <summary>The Manager grants the request, optionally until <paramref name="expiresAtUtc"/>.</summary>
    public void Grant(Guid managerUserId, DateTime? expiresAtUtc, DateTime nowUtc)
    {
        EnsureStatus(PermissionStatus.Requested, "Only a pending request can be granted.");

        if (expiresAtUtc is not null && expiresAtUtc <= nowUtc)
        {
            throw new DomainException("The expiry must be in the future.");
        }

        Status = PermissionStatus.Granted;
        DecidedByUserId = managerUserId;
        DecidedAtUtc = nowUtc;
        ExpiresAtUtc = expiresAtUtc;
    }

    /// <summary>The Manager declines the request.</summary>
    public void Reject(Guid managerUserId, string? note, DateTime nowUtc)
    {
        EnsureStatus(PermissionStatus.Requested, "Only a pending request can be rejected.");

        // Validate before changing anything, so a failed call leaves the request untouched.
        var validNote = Guard.Optional(note, "Note", TextMaxLength);

        Status = PermissionStatus.Rejected;
        DecidedByUserId = managerUserId;
        DecidedAtUtc = nowUtc;
        DecisionNote = validNote;
    }

    /// <summary>The Manager takes back a granted permission before (or without) its expiry.</summary>
    public void Revoke(DateTime nowUtc)
    {
        EnsureStatus(PermissionStatus.Granted, "Only a granted permission can be revoked.");

        Status = PermissionStatus.Revoked;
        RevokedAtUtc = nowUtc;
    }

    private void EnsureStatus(PermissionStatus expected, string message)
    {
        if (Status != expected)
        {
            throw new DomainException(message);
        }
    }
}
