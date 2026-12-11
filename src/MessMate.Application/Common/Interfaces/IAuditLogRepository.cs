using MessMate.Domain.Entities;

namespace MessMate.Application.Common.Interfaces;

/// <summary>
/// The append-only change history. There is deliberately no update or delete method.
/// </summary>
/// <remarks>
/// Lines are saved together with the change they describe, by the same SaveChanges call
/// (one database transaction), so a change is never stored without its history or vice versa.
/// </remarks>
public interface IAuditLogRepository
{
    /// <summary>Adds a history line; it is saved with the next SaveChanges of the same request.</summary>
    void Add(AuditLog entry);

    /// <summary>The most recent history lines of a mess, newest first.</summary>
    Task<IReadOnlyList<AuditLog>> ListRecentAsync(Guid messId, int take, CancellationToken cancellationToken = default);
}
