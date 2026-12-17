using MessMate.Domain.Entities;

namespace MessMate.Application.Common.Interfaces;

/// <summary>Stores shared bills (with their custom shares) and the payments members make towards them.</summary>
public interface IBillRepository
{
    /// <summary>Finds one bill by id, with its custom shares.</summary>
    Task<Bill?> FindByIdAsync(Guid billId, CancellationToken cancellationToken = default);

    /// <summary>All bills of one month, with their custom shares.</summary>
    Task<IReadOnlyList<Bill>> ListByMonthAsync(Guid monthPeriodId, CancellationToken cancellationToken = default);

    /// <summary>Adds a new bill (saved by <see cref="SaveChangesAsync"/>).</summary>
    void Add(Bill bill);

    /// <summary>Removes a bill (saved by <see cref="SaveChangesAsync"/>).</summary>
    void Remove(Bill bill);

    /// <summary>Finds one payment by id.</summary>
    Task<BillPayment?> FindPaymentByIdAsync(Guid paymentId, CancellationToken cancellationToken = default);

    /// <summary>All payments towards one month's bills.</summary>
    Task<IReadOnlyList<BillPayment>> ListPaymentsByMonthAsync(Guid monthPeriodId, CancellationToken cancellationToken = default);

    /// <summary>Adds a payment (saved by <see cref="SaveChangesAsync"/>).</summary>
    void AddPayment(BillPayment payment);

    /// <summary>Removes a payment (saved by <see cref="SaveChangesAsync"/>).</summary>
    void RemovePayment(BillPayment payment);

    /// <summary>Saves all pending changes, including audit log rows.</summary>
    Task SaveChangesAsync(CancellationToken cancellationToken = default);
}
