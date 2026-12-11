using MessMate.Domain.Entities;

namespace MessMate.Application.Common.Interfaces;

/// <summary>Stores meal-fund deposits.</summary>
public interface IDepositRepository
{
    /// <summary>Finds one deposit by id.</summary>
    Task<Deposit?> FindByIdAsync(Guid depositId, CancellationToken cancellationToken = default);

    /// <summary>All deposits of one month.</summary>
    Task<IReadOnlyList<Deposit>> ListByMonthAsync(Guid monthPeriodId, CancellationToken cancellationToken = default);

    /// <summary>Adds a new deposit (saved by <see cref="SaveChangesAsync"/>).</summary>
    void Add(Deposit deposit);

    /// <summary>Removes a deposit (saved by <see cref="SaveChangesAsync"/>).</summary>
    void Remove(Deposit deposit);

    /// <summary>Saves all pending changes, including audit log rows.</summary>
    Task SaveChangesAsync(CancellationToken cancellationToken = default);
}
