using MessMate.Application.Common.Interfaces;
using MessMate.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace MessMate.Infrastructure.Persistence.Repositories;

/// <summary>EF Core-backed implementation of <see cref="ICatalogRepository"/>.</summary>
/// <param name="dbContext">The database context.</param>
internal sealed class CatalogRepository(AppDbContext dbContext) : ICatalogRepository
{
    /// <inheritdoc />
    public async Task<IReadOnlyList<CatalogItem>> ListAsync(Guid messId, CancellationToken cancellationToken = default) =>
        await dbContext.CatalogItems.Where(i => i.MessId == messId).ToListAsync(cancellationToken);

    /// <inheritdoc />
    public Task<CatalogItem?> FindByIdAsync(Guid itemId, CancellationToken cancellationToken = default) =>
        dbContext.CatalogItems.SingleOrDefaultAsync(i => i.Id == itemId, cancellationToken);

    /// <inheritdoc />
    public void Add(CatalogItem item) => dbContext.CatalogItems.Add(item);

    /// <inheritdoc />
    public Task SaveChangesAsync(CancellationToken cancellationToken = default) =>
        dbContext.SaveChangesAsync(cancellationToken);
}
