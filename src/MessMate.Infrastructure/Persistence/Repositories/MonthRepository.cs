using MessMate.Application.Common.Interfaces;
using MessMate.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace MessMate.Infrastructure.Persistence.Repositories;

/// <summary>EF Core-backed implementation of <see cref="IMonthRepository"/>.</summary>
/// <param name="dbContext">The database context.</param>
internal sealed class MonthRepository(AppDbContext dbContext) : IMonthRepository
{
    /// <inheritdoc />
    public Task<MonthPeriod?> FindAsync(Guid messId, int year, int month, CancellationToken cancellationToken = default) =>
        dbContext.MonthPeriods.SingleOrDefaultAsync(
            m => m.MessId == messId && m.Year == year && m.Month == month, cancellationToken);

    /// <inheritdoc />
    public Task<MonthPeriod?> FindByIdAsync(Guid monthPeriodId, CancellationToken cancellationToken = default) =>
        dbContext.MonthPeriods.SingleOrDefaultAsync(m => m.Id == monthPeriodId, cancellationToken);

    /// <inheritdoc />
    public void Add(MonthPeriod month) => dbContext.MonthPeriods.Add(month);

    public Task SaveChangesAsync(CancellationToken cancellationToken = default) =>
        dbContext.SaveChangesAsync(cancellationToken);
}
