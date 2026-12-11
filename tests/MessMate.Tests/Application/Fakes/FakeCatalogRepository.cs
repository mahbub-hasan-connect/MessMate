using MessMate.Application.Common.Interfaces;
using MessMate.Domain.Entities;

namespace MessMate.Tests.Application.Fakes;

/// <summary>In-memory stand-in for the EF Core-backed catalog repository.</summary>
internal sealed class FakeCatalogRepository : ICatalogRepository
{
    private readonly List<CatalogItem> _items = [];

    public Task<IReadOnlyList<CatalogItem>> ListAsync(Guid messId, CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<CatalogItem>>(_items.Where(i => i.MessId == messId).ToList());

    public Task<CatalogItem?> FindByIdAsync(Guid itemId, CancellationToken cancellationToken = default) =>
        Task.FromResult(_items.SingleOrDefault(i => i.Id == itemId));

    public void Add(CatalogItem item) => _items.Add(item);

    public Task SaveChangesAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;
}
