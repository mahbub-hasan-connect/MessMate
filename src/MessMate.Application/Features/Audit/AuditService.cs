using MessMate.Application.Common;
using MessMate.Application.Common.Interfaces;

namespace MessMate.Application.Features.Audit;

/// <summary>One line of the change history, with the name of who made the change.</summary>
public sealed record AuditEntryResponse(
    DateTime AtUtc,
    Guid UserId,
    string UserName,
    string EntityName,
    string Action,
    string? OldValue,
    string? NewValue);

/// <summary>Lets the Manager read the mess's change history (FR-SYS-01, FR-PERM-04).</summary>
public sealed class AuditService(
    IMessRepository messRepository,
    IAuditLogRepository auditLog,
    IMemberProfileRepository profileRepository)
{
    /// <summary>Most lines returned in one call.</summary>
    public const int MaxTake = 200;

    /// <summary>The most recent changes in the mess, newest first (Manager only).</summary>
    /// <param name="userId">The caller.</param>
    /// <param name="messId">The mess.</param>
    /// <param name="take">How many lines (1–200).</param>
    /// <param name="cancellationToken">Allows the caller to cancel the operation.</param>
    public async Task<IReadOnlyList<AuditEntryResponse>> GetRecentAsync(
        Guid userId,
        Guid messId,
        int take,
        CancellationToken cancellationToken = default)
    {
        var mess = await messRepository.GetRequiredAsync(messId, cancellationToken);
        MessAccess.RequireManager(mess, userId);

        var entries = await auditLog.ListRecentAsync(messId, Math.Clamp(take, 1, MaxTake), cancellationToken);
        var names = await profileRepository.GetNamesAsync(entries.Select(e => e.UserId), cancellationToken);

        return entries
            .Select(e => new AuditEntryResponse(
                e.AtUtc, e.UserId, names[e.UserId], e.EntityName, e.Action, e.OldValue, e.NewValue))
            .ToList();
    }
}
