using MessMate.Application.Common.Interfaces;
using MessMate.Domain.Entities;

namespace MessMate.Tests.Application.Fakes;

/// <summary>In-memory stand-in for the EF Core-backed meal repository.</summary>
internal sealed class FakeMealRepository : IMealRepository
{
    private readonly List<MealEntry> _entries = [];

    public int EntryCount => _entries.Count;

    public Task<IReadOnlyList<MealEntry>> ListEntriesAsync(
        Guid messId,
        DateOnly from,
        DateOnly to,
        Guid? messMemberId = null,
        CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<MealEntry>>(_entries
            .Where(e => e.MessId == messId && e.Date >= from && e.Date <= to)
            .Where(e => messMemberId is null || e.MessMemberId == messMemberId)
            .ToList());

    public void AddEntry(MealEntry entry) => _entries.Add(entry);

    public Task SaveChangesAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;
}
