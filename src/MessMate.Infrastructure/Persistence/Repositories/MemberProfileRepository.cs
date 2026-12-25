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
    public async Task<IReadOnlyList<Guid>> FindUserIdsByPhoneAsync(string phone, CancellationToken cancellationToken = default) =>
        await dbContext.MemberProfiles.Where(p => p.Phone == phone).Select(p => p.UserId).ToListAsync(cancellationToken);

    /// <inheritdoc />
    public void Add(MemberProfile profile) => dbContext.MemberProfiles.Add(profile);

    /// <inheritdoc />
    public Task<ProfileChangeRequest?> FindPendingChangeAsync(Guid messMemberId, CancellationToken cancellationToken = default) =>
        dbContext.ProfileChangeRequests.FirstOrDefaultAsync(
            r => r.MessMemberId == messMemberId && r.Status == ProfileChangeStatus.Pending,
            cancellationToken);

    /// <inheritdoc />
    public Task<ProfileChangeRequest?> FindChangeAsync(Guid messId, Guid requestId, CancellationToken cancellationToken = default) =>
        dbContext.ProfileChangeRequests.FirstOrDefaultAsync(r => r.Id == requestId && r.MessId == messId, cancellationToken);

    /// <inheritdoc />
    public async Task<IReadOnlyList<ProfileChangeRequest>> ListPendingChangesAsync(Guid messId, CancellationToken cancellationToken = default) =>
        await dbContext.ProfileChangeRequests
            .Where(r => r.MessId == messId && r.Status == ProfileChangeStatus.Pending)
            .OrderBy(r => r.RequestedAtUtc)
            .ToListAsync(cancellationToken);

    /// <inheritdoc />
    public void AddChange(ProfileChangeRequest request) => dbContext.ProfileChangeRequests.Add(request);

    /// <inheritdoc />
    public Task SaveChangesAsync(CancellationToken cancellationToken = default) =>
        dbContext.SaveChangesAsync(cancellationToken);
}
