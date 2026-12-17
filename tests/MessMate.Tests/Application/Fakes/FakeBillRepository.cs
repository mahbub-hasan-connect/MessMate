using MessMate.Application.Common.Interfaces;
using MessMate.Domain.Entities;

namespace MessMate.Tests.Application.Fakes;

/// <summary>In-memory stand-in for the bill and bill payment tables.</summary>
internal sealed class FakeBillRepository : IBillRepository
{
    private readonly List<Bill> _bills = [];
    private readonly List<BillPayment> _payments = [];

    public int Count => _bills.Count;

    public Task<Bill?> FindByIdAsync(Guid billId, CancellationToken cancellationToken = default) =>
        Task.FromResult(_bills.SingleOrDefault(b => b.Id == billId));

    public Task<IReadOnlyList<Bill>> ListByMonthAsync(Guid monthPeriodId, CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<Bill>>(_bills.Where(b => b.MonthPeriodId == monthPeriodId).ToList());

    public void Add(Bill bill) => _bills.Add(bill);

    public void Remove(Bill bill) => _bills.Remove(bill);

    public Task<BillPayment?> FindPaymentByIdAsync(Guid paymentId, CancellationToken cancellationToken = default) =>
        Task.FromResult(_payments.SingleOrDefault(p => p.Id == paymentId));

    public Task<IReadOnlyList<BillPayment>> ListPaymentsByMonthAsync(Guid monthPeriodId, CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<BillPayment>>(_payments.Where(p => p.MonthPeriodId == monthPeriodId).ToList());

    public void AddPayment(BillPayment payment) => _payments.Add(payment);

    public void RemovePayment(BillPayment payment) => _payments.Remove(payment);

    public Task SaveChangesAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;
}
