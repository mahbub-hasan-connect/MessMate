using MessMate.Application.Common.Interfaces;
using MessMate.Domain.Entities;

namespace MessMate.Tests.Application.Fakes;

/// <summary>In-memory stand-in for the EF Core-backed mess repository.</summary>
internal sealed class FakeMessRepository : IMessRepository
{
    private readonly List<Mess> _messes = [];

    public Task<Mess?> FindByIdAsync(Guid messId, CancellationToken cancellationToken = default) =>
        Task.FromResult(_messes.SingleOrDefault(m => m.Id == messId));

    public Task<Mess?> FindByJoinCodeAsync(string joinCode, CancellationToken cancellationToken = default) =>
        Task.FromResult(_messes.SingleOrDefault(m => m.JoinCode == joinCode));

    public Task<IReadOnlyList<Mess>> FindByMemberUserIdAsync(Guid userId, CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<Mess>>(
            _messes.Where(m => m.Members.Any(member => member.UserId == userId)).ToList());

    public void Add(Mess mess) => _messes.Add(mess);

    public List<JoinRequest> JoinRequests { get; } = [];

    public Task<JoinRequest?> FindLatestJoinRequestAsync(Guid userId, CancellationToken cancellationToken = default) =>
        Task.FromResult(JoinRequests.Where(r => r.UserId == userId).MaxBy(r => r.RequestedAtUtc));

    public Task<JoinRequest?> FindJoinRequestAsync(Guid messId, Guid requestId, CancellationToken cancellationToken = default) =>
        Task.FromResult(JoinRequests.SingleOrDefault(r => r.Id == requestId && r.MessId == messId));

    public Task<IReadOnlyList<JoinRequest>> ListPendingJoinRequestsAsync(Guid messId, CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<JoinRequest>>(
            JoinRequests.Where(r => r.MessId == messId && r.Status == JoinRequestStatus.Pending).OrderBy(r => r.RequestedAtUtc).ToList());

    public void AddJoinRequest(JoinRequest request) => JoinRequests.Add(request);

    public void RemoveJoinRequest(JoinRequest request) => JoinRequests.Remove(request);

    public Task SaveChangesAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;
}
