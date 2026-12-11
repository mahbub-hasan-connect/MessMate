using MessMate.Application.Common.Interfaces;
using MessMate.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace MessMate.Infrastructure.Persistence.Repositories;

/// <summary>EF Core-backed implementation of <see cref="IMealRepository"/>.</summary>
/// <param name="dbContext">The database context.</param>
internal sealed class MealRepository(AppDbContext dbContext) : IMealRepository
{
    /// <inheritdoc />
    public async Task<IReadOnlyList<MealEntry>> ListEntriesAsync(
        Guid messId,
        DateOnly from,
        DateOnly to,
        Guid? messMemberId = null,
        CancellationToken cancellationToken = default)
    {
        var query = dbContext.MealEntries.Where(e => e.MessId == messId && e.Date >= from && e.Date <= to);

        if (messMemberId is { } memberId)
        {
            query = query.Where(e => e.MessMemberId == memberId);
        }

        return await query.ToListAsync(cancellationToken);
    }

    /// <inheritdoc />
    public void AddEntry(MealEntry entry) => dbContext.MealEntries.Add(entry);

    /// <inheritdoc />
    public Task SaveChangesAsync(CancellationToken cancellationToken = default) =>
        dbContext.SaveChangesAsync(cancellationToken);
}
