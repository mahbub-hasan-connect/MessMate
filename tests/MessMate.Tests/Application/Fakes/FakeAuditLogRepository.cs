using MessMate.Application.Common.Interfaces;
using MessMate.Domain.Entities;

namespace MessMate.Tests.Application.Fakes;

/// <summary>In-memory stand-in for the append-only audit log.</summary>
internal sealed class FakeAuditLogRepository : IAuditLogRepository
{
    public List<AuditLog> Entries { get; } = [];

    public void Add(AuditLog entry) => Entries.Add(entry);

    public Task<IReadOnlyList<AuditLog>> ListRecentAsync(Guid messId, int take, CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<AuditLog>>(Entries
            .Where(e => e.MessId == messId)
            .OrderByDescending(e => e.AtUtc)
            .Take(take)
            .ToList());
}
