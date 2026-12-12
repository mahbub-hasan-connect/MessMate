using MessMate.Domain.Entities;

namespace MessMate.Application.Common.Interfaces;

/// <summary>Stores shared bills (electricity, gas, cook, ...).</summary>
public interface IBillRepository
{
    /// <summary>Finds one bill by id.</summary>
    Task<Bill?> FindByIdAsync(Guid billId, CancellationToken cancellationToken = default);

    /// <summary>All bills of one month.</summary>
    Task<IReadOnlyList<Bill>> ListByMonthAsync(Guid monthPeriodId, CancellationToken cancellationToken = default);

    /// <summary>Adds a new bill (saved by <see cref="SaveChangesAsync"/>).</summary>
    void Add(Bill bill);

    /// <summary>Removes a bill (saved by <see cref="SaveChangesAsync"/>).</summary>
    void Remove(Bill bill);

    /// <summary>Saves all pending changes, including audit log rows.</summary>
    Task SaveChangesAsync(CancellationToken cancellationToken = default);
}
