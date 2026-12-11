using MessMate.Application.Common.Interfaces;
using MessMate.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace MessMate.Infrastructure.Persistence.Repositories;

/// <summary>EF Core-backed implementation of <see cref="IEditPermissionRepository"/>.</summary>
/// <param name="dbContext">The database context.</param>
internal sealed class EditPermissionRepository(AppDbContext dbContext) : IEditPermissionRepository
{
    /// <inheritdoc />
    public Task<EditPermission?> FindByIdAsync(Guid permissionId, CancellationToken cancellationToken = default) =>
        dbContext.EditPermissions.SingleOrDefaultAsync(p => p.Id == permissionId, cancellationToken);

    /// <inheritdoc />
    public async Task<IReadOnlyList<EditPermission>> ListByMessAsync(Guid messId, CancellationToken cancellationToken = default) =>
        await dbContext.EditPermissions
            .Where(p => p.MessId == messId)
            .OrderByDescending(p => p.RequestedAtUtc)
            .ToListAsync(cancellationToken);

    /// <inheritdoc />
    public void Add(EditPermission permission) => dbContext.EditPermissions.Add(permission);

    /// <inheritdoc />
    public Task SaveChangesAsync(CancellationToken cancellationToken = default) =>
        dbContext.SaveChangesAsync(cancellationToken);
}
