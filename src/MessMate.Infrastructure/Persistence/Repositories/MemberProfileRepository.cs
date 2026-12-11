using MessMate.Application.Common.Interfaces;
using MessMate.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace MessMate.Infrastructure.Persistence.Repositories;

/// <summary>EF Core-backed implementation of <see cref="IMemberProfileRepository"/>.</summary>
/// <param name="dbContext">The database context.</param>
internal sealed class MemberProfileRepository(AppDbContext dbContext) : IMemberProfileRepository
{
    /// <inheritdoc />
    public Task<MemberProfile?> FindByUserIdAsync(Guid userId, CancellationToken cancellationToken = default) =>
        dbContext.MemberProfiles.SingleOrDefaultAsync(p => p.UserId == userId, cancellationToken);

    /// <inheritdoc />
    public async Task<IReadOnlyList<MemberProfile>> FindByUserIdsAsync(
        IReadOnlyCollection<Guid> userIds,
        CancellationToken cancellationToken = default)
    {
        var ids = userIds.ToArray(); // Translated by EF Core into a single SQL "IN (...)" query.
        return await dbContext.MemberProfiles
            .Where(p => ids.Contains(p.UserId))
            .ToListAsync(cancellationToken);
    }

    /// <inheritdoc />
    public void Add(MemberProfile profile) => dbContext.MemberProfiles.Add(profile);

    /// <inheritdoc />
    public Task SaveChangesAsync(CancellationToken cancellationToken = default) =>
        dbContext.SaveChangesAsync(cancellationToken);
}
