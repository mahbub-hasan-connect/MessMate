using MessMate.Application.Common.Interfaces;
using MessMate.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace MessMate.Infrastructure.Persistence.Repositories;

/// <summary>EF Core implementation of <see cref="IBillRepository"/>.</summary>
internal sealed class BillRepository(AppDbContext dbContext) : IBillRepository
{
    public Task<Bill?> FindByIdAsync(Guid billId, CancellationToken cancellationToken = default) =>
        dbContext.Bills.SingleOrDefaultAsync(b => b.Id == billId, cancellationToken);

    public async Task<IReadOnlyList<Bill>> ListByMonthAsync(Guid monthPeriodId, CancellationToken cancellationToken = default) =>
        await dbContext.Bills.Where(b => b.MonthPeriodId == monthPeriodId).ToListAsync(cancellationToken);

    public void Add(Bill bill) => dbContext.Bills.Add(bill);

    public void Remove(Bill bill) => dbContext.Bills.Remove(bill);

    public Task SaveChangesAsync(CancellationToken cancellationToken = default) =>
        dbContext.SaveChangesAsync(cancellationToken);
}
