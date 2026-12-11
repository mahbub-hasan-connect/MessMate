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
