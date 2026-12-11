using MessMate.Domain.Entities;

namespace MessMate.Application.Common.Interfaces;

/// <summary>Persistence for meal entries. (Months live in <see cref="IMonthRepository"/>.)</summary>
public interface IMealRepository
{
    /// <summary>
    /// The stored meal entries of a mess between two dates (inclusive), optionally for one member only.
    /// Days without an entry are not returned — they count as the mess's auto count (0 when off).
    /// </summary>
    Task<IReadOnlyList<MealEntry>> ListEntriesAsync(
        Guid messId,
        DateOnly from,
        DateOnly to,
        Guid? messMemberId = null,
        CancellationToken cancellationToken = default);

    /// <summary>Marks a new meal entry to be inserted on the next save.</summary>
    void AddEntry(MealEntry entry);

    /// <summary>Persists all pending changes (including audit log lines added in the same request).</summary>
    Task SaveChangesAsync(CancellationToken cancellationToken = default);
}
