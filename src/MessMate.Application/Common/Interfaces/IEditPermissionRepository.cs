using MessMate.Domain.Entities;

namespace MessMate.Application.Common.Interfaces;

/// <summary>Persistence for edit-permission requests and grants.</summary>
public interface IEditPermissionRepository
{
    /// <summary>Finds a permission by id, or null.</summary>
    Task<EditPermission?> FindByIdAsync(Guid permissionId, CancellationToken cancellationToken = default);

    /// <summary>Every permission request in a mess, newest first.</summary>
    Task<IReadOnlyList<EditPermission>> ListByMessAsync(Guid messId, CancellationToken cancellationToken = default);

    /// <summary>Marks a new request to be inserted on the next save.</summary>
    void Add(EditPermission permission);

    /// <summary>Persists all pending changes (including audit log lines added in the same request).</summary>
    Task SaveChangesAsync(CancellationToken cancellationToken = default);
}
