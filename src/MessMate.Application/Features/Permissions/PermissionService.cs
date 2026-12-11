using MessMate.Application.Common;
using MessMate.Application.Common.Exceptions;
using MessMate.Application.Common.Interfaces;
using MessMate.Domain.Common;
using MessMate.Domain.Entities;
using MessMate.Domain.Enums;

namespace MessMate.Application.Features.Permissions;

/// <summary>
/// Edit permissions: a member requests rights to an area, the Manager grants (optionally with
/// an expiry), rejects or revokes (FR-PERM-03). Every step is written to the audit log (FR-PERM-04).
/// </summary>
public sealed class PermissionService(
    IMessRepository messRepository,
    IEditPermissionRepository permissionRepository,
    IAuditLogRepository auditLog,
    IMemberProfileRepository profileRepository,
    TimeProvider timeProvider)
{
    private DateTime NowUtc => timeProvider.GetUtcNow().UtcDateTime;

    /// <summary>An active member asks for edit rights to an area.</summary>
    public async Task<PermissionResponse> RequestAsync(
        Guid userId,
        Guid messId,
        RequestPermissionRequest request,
        CancellationToken cancellationToken = default)
    {
        var mess = await messRepository.GetRequiredAsync(messId, cancellationToken);
        var me = MessAccess.RequireActiveMember(mess, userId);

        if (me.Role == MemberRole.Manager)
        {
            throw new DomainException("The Manager can already edit everything.");
        }

        var existing = await permissionRepository.ListByMessAsync(messId, cancellationToken);
        if (existing.Any(p => p.MessMemberId == me.Id && p.Area == request.Area && p.IsOpen(NowUtc)))
        {
            throw new DomainException($"You already have a pending or active {request.Area} permission.");
        }

        var permission = EditPermission.Request(messId, me.Id, request.Area, request.Reason, NowUtc);
        permissionRepository.Add(permission);
        Audit(permission, userId, "PermissionRequested", null, $"{permission.Area}: {permission.Reason}");

        await permissionRepository.SaveChangesAsync(cancellationToken);
        return (await ToResponseAsync(mess, [permission], cancellationToken))[0];
    }

    /// <summary>The Manager sees every request in the mess; a member sees only their own.</summary>
    public async Task<IReadOnlyList<PermissionResponse>> ListAsync(
        Guid userId,
        Guid messId,
        CancellationToken cancellationToken = default)
    {
        var mess = await messRepository.GetRequiredAsync(messId, cancellationToken);
        var me = MessAccess.RequireActiveMember(mess, userId);

        var permissions = await permissionRepository.ListByMessAsync(messId, cancellationToken);
        var visible = me.Role == MemberRole.Manager
            ? permissions
            : permissions.Where(p => p.MessMemberId == me.Id).ToList();

        return await ToResponseAsync(mess, visible, cancellationToken);
    }

    /// <summary>The Manager grants a pending request, optionally until an expiry.</summary>
    public Task<PermissionResponse> GrantAsync(
        Guid userId,
        Guid messId,
        Guid permissionId,
        GrantPermissionRequest request,
        CancellationToken cancellationToken = default) =>
        DecideAsync(userId, messId, permissionId, "PermissionGranted", p =>
        {
            p.Grant(userId, request.ExpiresAtUtc, NowUtc);
            return p.ExpiresAtUtc is { } until ? $"{p.Area} until {until:yyyy-MM-dd HH:mm} UTC" : $"{p.Area}, no expiry";
        }, cancellationToken);

    /// <summary>The Manager rejects a pending request.</summary>
    public Task<PermissionResponse> RejectAsync(
        Guid userId,
        Guid messId,
        Guid permissionId,
        RejectPermissionRequest request,
        CancellationToken cancellationToken = default) =>
        DecideAsync(userId, messId, permissionId, "PermissionRejected", p =>
        {
            p.Reject(userId, request.Note, NowUtc);
            return $"{p.Area}: {p.DecisionNote ?? "no note"}";
        }, cancellationToken);

    /// <summary>The Manager takes back a granted permission.</summary>
    public Task<PermissionResponse> RevokeAsync(
        Guid userId,
        Guid messId,
        Guid permissionId,
        CancellationToken cancellationToken = default) =>
        DecideAsync(userId, messId, permissionId, "PermissionRevoked", p =>
        {
            p.Revoke(NowUtc);
            return p.Area.ToString();
        }, cancellationToken);

    /// <summary>
    /// Shared Manager flow: load, check, change, log, save. <c>decision</c> applies the
    /// change and returns the text for the audit log.
    /// </summary>
    private async Task<PermissionResponse> DecideAsync(
        Guid userId,
        Guid messId,
        Guid permissionId,
        string action,
        Func<EditPermission, string> decision,
        CancellationToken cancellationToken)
    {
        var mess = await messRepository.GetRequiredAsync(messId, cancellationToken);
        MessAccess.RequireManager(mess, userId);

        var permission = await permissionRepository.FindByIdAsync(permissionId, cancellationToken);
        if (permission is null || permission.MessId != messId)
        {
            throw new NotFoundException("Permission request not found.");
        }

        var before = permission.Status.ToString();
        var after = decision(permission);
        Audit(permission, userId, action, before, after);

        await permissionRepository.SaveChangesAsync(cancellationToken);
        return (await ToResponseAsync(mess, [permission], cancellationToken))[0];
    }

    private void Audit(EditPermission permission, Guid userId, string action, string? before, string? after) =>
        auditLog.Add(AuditLog.Record(
            permission.MessId, userId, nameof(EditPermission), permission.Id, action, before, after, NowUtc));

    private async Task<IReadOnlyList<PermissionResponse>> ToResponseAsync(
        Mess mess,
        IReadOnlyList<EditPermission> permissions,
        CancellationToken cancellationToken)
    {
        var userIdByMember = mess.Members.ToDictionary(m => m.Id, m => m.UserId);
        var names = await profileRepository.GetNamesAsync(
            permissions.Select(p => userIdByMember[p.MessMemberId]), cancellationToken);

        return permissions
            .Select(p => new PermissionResponse(
                p.Id,
                p.MessMemberId,
                names[userIdByMember[p.MessMemberId]],
                p.Area,
                p.Status,
                p.IsActive(NowUtc),
                p.Reason,
                p.RequestedAtUtc,
                p.ExpiresAtUtc,
                p.DecisionNote))
            .ToList();
    }
}
