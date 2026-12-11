using System.ComponentModel.DataAnnotations;
using MessMate.Domain.Enums;

namespace MessMate.Application.Features.Permissions;

// Request and response shapes for edit permissions (FR-PERM-03).

/// <summary>A member asks for edit rights to one area.</summary>
/// <param name="Area">"Meals", "Bazar" or "Utility".</param>
/// <param name="Reason">Why it is needed, shown to the Manager.</param>
public sealed record RequestPermissionRequest(PermissionArea Area, [property: Required] string Reason);

/// <summary>The Manager grants a request.</summary>
/// <param name="ExpiresAtUtc">When it stops working on its own (UTC); leave empty for no expiry.</param>
public sealed record GrantPermissionRequest(DateTime? ExpiresAtUtc);

/// <summary>The Manager rejects a request.</summary>
/// <param name="Note">Optional explanation for the member.</param>
public sealed record RejectPermissionRequest(string? Note);

/// <summary>An edit-permission request or grant. <c>IsActive</c> is true while it lets the member edit.</summary>
public sealed record PermissionResponse(
    Guid PermissionId,
    Guid MemberId,
    string MemberName,
    PermissionArea Area,
    PermissionStatus Status,
    bool IsActive,
    string Reason,
    DateTime RequestedAtUtc,
    DateTime? ExpiresAtUtc,
    string? DecisionNote);
