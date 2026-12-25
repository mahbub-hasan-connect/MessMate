using MessMate.Application.Common.Interfaces;
using MessMate.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace MessMate.Infrastructure.Persistence.Repositories;

/// <summary>EF Core-backed implementation of <see cref="IMessRepository"/>.</summary>
/// <param name="dbContext">The database context.</param>
internal sealed class MessRepository(AppDbContext dbContext) : IMessRepository
{
    /// <inheritdoc />
    public Task<Mess?> FindByIdAsync(Guid messId, CancellationToken cancellationToken = default) =>
        FullyLoaded().SingleOrDefaultAsync(m => m.Id == messId, cancellationToken);

    /// <inheritdoc />
    public Task<Mess?> FindByJoinCodeAsync(string joinCode, CancellationToken cancellationToken = default) =>
        FullyLoaded().SingleOrDefaultAsync(m => m.JoinCode == joinCode, cancellationToken);

    /// <inheritdoc />
    public async Task<IReadOnlyList<Mess>> FindByMemberUserIdAsync(
        Guid userId,
        CancellationToken cancellationToken = default) =>
        await FullyLoaded()
            .Where(m => m.Members.Any(member => member.UserId == userId))
            .OrderBy(m => m.Name)
            .ToListAsync(cancellationToken);

    /// <inheritdoc />
    public void Add(Mess mess) => dbContext.Messes.Add(mess);

    /// <inheritdoc />
    public Task<JoinRequest?> FindLatestJoinRequestAsync(Guid userId, CancellationToken cancellationToken = default) =>
        dbContext.JoinRequests
            .Where(r => r.UserId == userId)
            .OrderByDescending(r => r.RequestedAtUtc)
            .FirstOrDefaultAsync(cancellationToken);

    /// <inheritdoc />
    public Task<JoinRequest?> FindJoinRequestAsync(Guid messId, Guid requestId, CancellationToken cancellationToken = default) =>
        dbContext.JoinRequests.FirstOrDefaultAsync(r => r.Id == requestId && r.MessId == messId, cancellationToken);

    /// <inheritdoc />
    public async Task<IReadOnlyList<JoinRequest>> ListPendingJoinRequestsAsync(Guid messId, CancellationToken cancellationToken = default) =>
        await dbContext.JoinRequests
            .Where(r => r.MessId == messId && r.Status == JoinRequestStatus.Pending)
            .OrderBy(r => r.RequestedAtUtc)
            .ToListAsync(cancellationToken);

    /// <inheritdoc />
    public void AddJoinRequest(JoinRequest request) => dbContext.JoinRequests.Add(request);

    /// <inheritdoc />
    public void RemoveJoinRequest(JoinRequest request) => dbContext.JoinRequests.Remove(request);

    /// <inheritdoc />
    public Task SaveChangesAsync(CancellationToken cancellationToken = default) =>
        dbContext.SaveChangesAsync(cancellationToken);

    /// <summary>
    /// Loads the whole aggregate: members (with their rule acceptances) and all rules
    /// versions, because the Mess entity's business rules depend on them.
    /// </summary>
    /// <remarks>
    /// AsSplitQuery runs one SQL query per collection instead of one big JOIN, which
    /// avoids multiplying rows (members × acceptances × rules) as a mess grows.
    /// </remarks>
    private IQueryable<Mess> FullyLoaded() =>
        dbContext.Messes
            .Include(m => m.Members)
                .ThenInclude(member => member.RuleAcceptances)
            .Include(m => m.Rules)
            .AsSplitQuery();
}
