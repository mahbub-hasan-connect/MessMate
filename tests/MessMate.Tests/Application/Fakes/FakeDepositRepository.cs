using MessMate.Application.Common.Interfaces;
using MessMate.Domain.Entities;

namespace MessMate.Tests.Application.Fakes;

/// <summary>In-memory stand-in for the deposit table.</summary>
internal sealed class FakeDepositRepository : IDepositRepository
{
    private readonly List<Deposit> _deposits = [];

    public int Count => _deposits.Count;

    public Task<Deposit?> FindByIdAsync(Guid depositId, CancellationToken cancellationToken = default) =>
        Task.FromResult(_deposits.SingleOrDefault(d => d.Id == depositId));

    public Task<IReadOnlyList<Deposit>> ListByMonthAsync(Guid monthPeriodId, CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<Deposit>>(_deposits.Where(d => d.MonthPeriodId == monthPeriodId).ToList());

    public void Add(Deposit deposit) => _deposits.Add(deposit);

    public void Remove(Deposit deposit) => _deposits.Remove(deposit);

    public Task SaveChangesAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;
}
