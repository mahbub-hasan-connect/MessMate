using MessMate.Application.Common.Interfaces;
using MessMate.Domain.Entities;
using MessMate.Domain.Enums;

namespace MessMate.Tests.Application.Fakes;

/// <summary>In-memory stand-in for the EF Core-backed bazar repository.</summary>
internal sealed class FakeBazarRepository : IBazarRepository
{
    private readonly List<BazarEntry> _entries = [];

    public int Count => _entries.Count;

    public Task<BazarEntry?> FindByIdAsync(Guid entryId, CancellationToken cancellationToken = default) =>
        Task.FromResult(_entries.SingleOrDefault(e => e.Id == entryId));

    public Task<IReadOnlyList<BazarEntry>> ListByMonthAsync(Guid monthPeriodId, CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<BazarEntry>>(_entries.Where(e => e.MonthPeriodId == monthPeriodId).ToList());

    public Task<IReadOnlyList<BazarEntry>> ListApprovedSinceAsync(Guid messId, DateOnly from, CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<BazarEntry>>(_entries
            .Where(e => e.MessId == messId && e.Status == BazarStatus.Approved && e.Date >= from)
            .ToList());

    public void Add(BazarEntry entry) => _entries.Add(entry);

    public void Remove(BazarEntry entry) => _entries.Remove(entry);

    public Task SaveChangesAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;
}
