using MessMate.Application.Common.Interfaces;
using MessMate.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace MessMate.Infrastructure.Persistence.Repositories;

/// <summary>EF Core implementation of <see cref="IDepositRepository"/>.</summary>
internal sealed class DepositRepository(AppDbContext dbContext) : IDepositRepository
{
    public Task<Deposit?> FindByIdAsync(Guid depositId, CancellationToken cancellationToken = default) =>
        dbContext.Deposits.SingleOrDefaultAsync(d => d.Id == depositId, cancellationToken);

    public async Task<IReadOnlyList<Deposit>> ListByMonthAsync(Guid monthPeriodId, CancellationToken cancellationToken = default) =>
        await dbContext.Deposits.Where(d => d.MonthPeriodId == monthPeriodId).ToListAsync(cancellationToken);

    public void Add(Deposit deposit) => dbContext.Deposits.Add(deposit);

    public void Remove(Deposit deposit) => dbContext.Deposits.Remove(deposit);

    public Task SaveChangesAsync(CancellationToken cancellationToken = default) =>
        dbContext.SaveChangesAsync(cancellationToken);
}
