using MessMate.Application.Common.Interfaces;
using MessMate.Domain.Entities;

namespace MessMate.Tests.Application.Fakes;

/// <summary>In-memory stand-in for the EF Core-backed permission repository.</summary>
internal sealed class FakeEditPermissionRepository : IEditPermissionRepository
{
    private readonly List<EditPermission> _permissions = [];

    public Task<EditPermission?> FindByIdAsync(Guid permissionId, CancellationToken cancellationToken = default) =>
        Task.FromResult(_permissions.SingleOrDefault(p => p.Id == permissionId));

    public Task<IReadOnlyList<EditPermission>> ListByMessAsync(Guid messId, CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<EditPermission>>(_permissions.Where(p => p.MessId == messId).ToList());

    public void Add(EditPermission permission) => _permissions.Add(permission);

    public Task SaveChangesAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;
}
