using MessMate.Application.Common.Interfaces;
using MessMate.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace MessMate.Infrastructure.Persistence.Repositories;

/// <summary>EF Core-backed implementation of <see cref="IAuditLogRepository"/>.</summary>
/// <param name="dbContext">The database context (shared per request, so lines save with the change).</param>
internal sealed class AuditLogRepository(AppDbContext dbContext) : IAuditLogRepository
{
    /// <inheritdoc />
    public void Add(AuditLog entry) => dbContext.AuditLogs.Add(entry);

    /// <inheritdoc />
    public async Task<IReadOnlyList<AuditLog>> ListRecentAsync(Guid messId, int take, CancellationToken cancellationToken = default) =>
        await dbContext.AuditLogs
            .AsNoTracking() // read-only history
            .Where(a => a.MessId == messId)
            .OrderByDescending(a => a.AtUtc)
            .Take(take)
            .ToListAsync(cancellationToken);
}
