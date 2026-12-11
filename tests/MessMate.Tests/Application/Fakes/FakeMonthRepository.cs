using MessMate.Application.Common.Interfaces;
using MessMate.Domain.Entities;

namespace MessMate.Tests.Application.Fakes;

/// <summary>In-memory stand-in for the EF Core-backed month repository.</summary>
internal sealed class FakeMonthRepository : IMonthRepository
{
    private readonly List<MonthPeriod> _months = [];

    public Task<MonthPeriod?> FindAsync(Guid messId, int year, int month, CancellationToken cancellationToken = default) =>
        Task.FromResult(_months.SingleOrDefault(m => m.MessId == messId && m.Year == year && m.Month == month));

    public Task<MonthPeriod?> FindByIdAsync(Guid monthPeriodId, CancellationToken cancellationToken = default) =>
        Task.FromResult(_months.SingleOrDefault(m => m.Id == monthPeriodId));

    public void Add(MonthPeriod month) => _months.Add(month);

    public Task SaveChangesAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;
}
