using MessMate.Application.Common.Interfaces;
using MessMate.Domain.Entities;

namespace MessMate.Tests.Application.Fakes;

/// <summary>In-memory stand-in for the EF Core-backed profile repository.</summary>
internal sealed class FakeMemberProfileRepository : IMemberProfileRepository
{
    private readonly Dictionary<Guid, MemberProfile> _byUserId = [];

    public int Count => _byUserId.Count;

    public Task<MemberProfile?> FindByUserIdAsync(Guid userId, CancellationToken cancellationToken = default) =>
        Task.FromResult(_byUserId.GetValueOrDefault(userId));

    public Task<IReadOnlyList<MemberProfile>> FindByUserIdsAsync(
        IReadOnlyCollection<Guid> userIds,
        CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<MemberProfile>>(
            userIds.Where(_byUserId.ContainsKey).Select(id => _byUserId[id]).ToList());

    public void Add(MemberProfile profile) => _byUserId[profile.UserId] = profile;

    public Task SaveChangesAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;
}
