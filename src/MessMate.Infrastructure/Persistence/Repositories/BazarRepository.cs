using MessMate.Application.Common.Interfaces;
using MessMate.Domain.Entities;
using MessMate.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace MessMate.Infrastructure.Persistence.Repositories;

/// <summary>EF Core-backed implementation of <see cref="IBazarRepository"/>. Lines are always loaded.</summary>
/// <param name="dbContext">The database context.</param>
internal sealed class BazarRepository(AppDbContext dbContext) : IBazarRepository
{
    /// <inheritdoc />
    public Task<BazarEntry?> FindByIdAsync(Guid entryId, CancellationToken cancellationToken = default) =>
        WithLines().SingleOrDefaultAsync(e => e.Id == entryId, cancellationToken);

    /// <inheritdoc />
    public async Task<IReadOnlyList<BazarEntry>> ListByMonthAsync(Guid monthPeriodId, CancellationToken cancellationToken = default) =>
        await WithLines().Where(e => e.MonthPeriodId == monthPeriodId).ToListAsync(cancellationToken);

    /// <inheritdoc />
    public async Task<IReadOnlyList<BazarEntry>> ListApprovedSinceAsync(
        Guid messId,
        DateOnly from,
        CancellationToken cancellationToken = default) =>
        await WithLines()
            .AsNoTracking() // read-only, only used for price hints
            .Where(e => e.MessId == messId && e.Status == BazarStatus.Approved && e.Date >= from)
            .ToListAsync(cancellationToken);

    /// <inheritdoc />
    public void Add(BazarEntry entry) => dbContext.BazarEntries.Add(entry);

    /// <inheritdoc />
    public void Remove(BazarEntry entry) => dbContext.BazarEntries.Remove(entry);

    /// <inheritdoc />
    public Task SaveChangesAsync(CancellationToken cancellationToken = default) =>
        dbContext.SaveChangesAsync(cancellationToken);

    private IQueryable<BazarEntry> WithLines() => dbContext.BazarEntries.Include(e => e.Lines);
}
