using MessMate.Application.Common.Interfaces;
using MessMate.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace MessMate.Infrastructure.Persistence.Repositories;

/// <summary>EF Core implementation of <see cref="IBillRepository"/>.</summary>
internal sealed class BillRepository(AppDbContext dbContext) : IBillRepository
{
    public Task<Bill?> FindByIdAsync(Guid billId, CancellationToken cancellationToken = default) =>
        dbContext.Bills.Include(b => b.FixedShares).SingleOrDefaultAsync(b => b.Id == billId, cancellationToken);

    public async Task<IReadOnlyList<Bill>> ListByMonthAsync(Guid monthPeriodId, CancellationToken cancellationToken = default) =>
        await dbContext.Bills.Include(b => b.FixedShares).Where(b => b.MonthPeriodId == monthPeriodId).ToListAsync(cancellationToken);

    public void Add(Bill bill) => dbContext.Bills.Add(bill);

    public void Remove(Bill bill) => dbContext.Bills.Remove(bill);

    public Task<BillPayment?> FindPaymentByIdAsync(Guid paymentId, CancellationToken cancellationToken = default) =>
        dbContext.BillPayments.SingleOrDefaultAsync(p => p.Id == paymentId, cancellationToken);

    public async Task<IReadOnlyList<BillPayment>> ListPaymentsByMonthAsync(Guid monthPeriodId, CancellationToken cancellationToken = default) =>
        await dbContext.BillPayments.Where(p => p.MonthPeriodId == monthPeriodId).ToListAsync(cancellationToken);

    public void AddPayment(BillPayment payment) => dbContext.BillPayments.Add(payment);

    public void RemovePayment(BillPayment payment) => dbContext.BillPayments.Remove(payment);

    public Task SaveChangesAsync(CancellationToken cancellationToken = default) =>
        dbContext.SaveChangesAsync(cancellationToken);
}
