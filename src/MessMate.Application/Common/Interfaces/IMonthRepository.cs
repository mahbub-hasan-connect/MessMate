using MessMate.Domain.Entities;

namespace MessMate.Application.Common.Interfaces;

/// <summary>Persistence for a mess's months, shared by meals, bazar and (later) deposits.</summary>
public interface IMonthRepository
{
    /// <summary>Finds a mess's month, or null if nothing has been recorded in it yet.</summary>
    Task<MonthPeriod?> FindAsync(Guid messId, int year, int month, CancellationToken cancellationToken = default);

    /// <summary>Finds a month by id, or null.</summary>
    Task<MonthPeriod?> FindByIdAsync(Guid monthPeriodId, CancellationToken cancellationToken = default);

    /// <summary>Marks a newly opened month to be inserted on the next save.</summary>
    void Add(MonthPeriod month);

    /// <summary>Saves all pending changes, including audit log rows.</summary>
    Task SaveChangesAsync(CancellationToken cancellationToken = default);
}
