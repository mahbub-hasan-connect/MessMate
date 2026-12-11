using MessMate.Domain.Entities;

namespace MessMate.Application.Common.Interfaces;

/// <summary>Persistence for bazar entries. Every entry is returned with its lines loaded.</summary>
public interface IBazarRepository
{
    /// <summary>Finds an entry by id, or null.</summary>
    Task<BazarEntry?> FindByIdAsync(Guid entryId, CancellationToken cancellationToken = default);

    /// <summary>All entries of one month, any status.</summary>
    Task<IReadOnlyList<BazarEntry>> ListByMonthAsync(Guid monthPeriodId, CancellationToken cancellationToken = default);

    /// <summary>Approved entries of a mess dated on or after <paramref name="from"/> (for "last price" hints).</summary>
    Task<IReadOnlyList<BazarEntry>> ListApprovedSinceAsync(Guid messId, DateOnly from, CancellationToken cancellationToken = default);

    /// <summary>Marks a new entry to be inserted on the next save.</summary>
    void Add(BazarEntry entry);

    /// <summary>Marks an entry (and its lines) to be deleted on the next save.</summary>
    void Remove(BazarEntry entry);

    /// <summary>Persists all pending changes (including audit log lines added in the same request).</summary>
    Task SaveChangesAsync(CancellationToken cancellationToken = default);
}
