using MessMate.Application.Common.Interfaces;
using MessMate.Domain.Entities;

namespace MessMate.Tests.Application.Fakes;

/// <summary>In-memory stand-in for the bill table.</summary>
internal sealed class FakeBillRepository : IBillRepository
{
    private readonly List<Bill> _bills = [];

    public int Count => _bills.Count;

    public Task<Bill?> FindByIdAsync(Guid billId, CancellationToken cancellationToken = default) =>
        Task.FromResult(_bills.SingleOrDefault(b => b.Id == billId));

    public Task<IReadOnlyList<Bill>> ListByMonthAsync(Guid monthPeriodId, CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<Bill>>(_bills.Where(b => b.MonthPeriodId == monthPeriodId).ToList());

    public void Add(Bill bill) => _bills.Add(bill);

    public void Remove(Bill bill) => _bills.Remove(bill);

    public Task SaveChangesAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;
}
