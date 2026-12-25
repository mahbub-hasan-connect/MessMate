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

    public Task<IReadOnlyList<Guid>> FindUserIdsByPhoneAsync(string phone, CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<Guid>>(_byUserId.Values.Where(p => p.Phone == phone).Select(p => p.UserId).ToList());

    public void Add(MemberProfile profile) => _byUserId[profile.UserId] = profile;

    public List<ProfileChangeRequest> Changes { get; } = [];

    public Task<ProfileChangeRequest?> FindPendingChangeAsync(Guid messMemberId, CancellationToken cancellationToken = default) =>
        Task.FromResult(Changes.FirstOrDefault(r => r.MessMemberId == messMemberId && r.Status == ProfileChangeStatus.Pending));

    public Task<ProfileChangeRequest?> FindChangeAsync(Guid messId, Guid requestId, CancellationToken cancellationToken = default) =>
        Task.FromResult(Changes.FirstOrDefault(r => r.Id == requestId && r.MessId == messId));

    public Task<IReadOnlyList<ProfileChangeRequest>> ListPendingChangesAsync(Guid messId, CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<ProfileChangeRequest>>(
            Changes.Where(r => r.MessId == messId && r.Status == ProfileChangeStatus.Pending).OrderBy(r => r.RequestedAtUtc).ToList());

    public void AddChange(ProfileChangeRequest request) => Changes.Add(request);

    public Task SaveChangesAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;
}
