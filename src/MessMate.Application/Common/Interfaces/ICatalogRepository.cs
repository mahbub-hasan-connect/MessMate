using MessMate.Domain.Entities;

namespace MessMate.Application.Common.Interfaces;

/// <summary>Persistence for a mess's bazar item catalog.</summary>
public interface ICatalogRepository
{
    /// <summary>Every item in the mess's catalog, archived ones included.</summary>
    Task<IReadOnlyList<CatalogItem>> ListAsync(Guid messId, CancellationToken cancellationToken = default);

    /// <summary>Finds an item by id, or null.</summary>
    Task<CatalogItem?> FindByIdAsync(Guid itemId, CancellationToken cancellationToken = default);

    /// <summary>Marks a new item to be inserted on the next save.</summary>
    void Add(CatalogItem item);

    /// <summary>Persists all pending changes (including audit log lines added in the same request).</summary>
    Task SaveChangesAsync(CancellationToken cancellationToken = default);
}
