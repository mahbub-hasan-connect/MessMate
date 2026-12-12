using MessMate.Application.Common;
using MessMate.Application.Common.Exceptions;
using MessMate.Application.Common.Interfaces;
using MessMate.Domain.Common;
using MessMate.Domain.Entities;
using MessMate.Domain.Enums;

namespace MessMate.Application.Features.Bazar;

/// <summary>
/// The mess's bazar item catalog: every member can read it; the Manager adds, edits,
/// archives and restores items (FR-BAZ-01/02/05/09).
/// </summary>
public sealed class CatalogService(
    IMessRepository messRepository,
    ICatalogRepository catalogRepository,
    IBazarRepository bazarRepository,
    IAuditLogRepository auditLog,
    TimeProvider timeProvider)
{
    /// <summary>How far back to look for an item's last approved price.</summary>
    public const int LastPriceLookbackDays = 120;

    /// <summary>How far back bazar lines are searched for item names to suggest.</summary>
    public const int ItemNameLookbackDays = 365;

    /// <summary>
    /// A starter list of items common in Bangladeshi messes, so a new mess does not start empty.
    /// The Manager can rename, archive or add to these.
    /// </summary>
    public static readonly IReadOnlyList<(string Name, ItemCategory Category, MeasureUnit Unit)> DefaultItems =
    [
        ("Potato", ItemCategory.Vegetables, MeasureUnit.Kg),
        ("Onion", ItemCategory.Vegetables, MeasureUnit.Kg),
        ("Garlic", ItemCategory.Vegetables, MeasureUnit.Kg),
        ("Ginger", ItemCategory.Vegetables, MeasureUnit.Kg),
        ("Green chili", ItemCategory.Vegetables, MeasureUnit.Kg),
        ("Tomato", ItemCategory.Vegetables, MeasureUnit.Kg),
        ("Brinjal", ItemCategory.Vegetables, MeasureUnit.Kg),
        ("Pumpkin", ItemCategory.Vegetables, MeasureUnit.Kg),
        ("Leafy greens", ItemCategory.Vegetables, MeasureUnit.Kg),
        ("Cauliflower", ItemCategory.Vegetables, MeasureUnit.Piece),
        ("Cabbage", ItemCategory.Vegetables, MeasureUnit.Piece),
        ("Lemon", ItemCategory.Vegetables, MeasureUnit.Piece),
        ("Chicken", ItemCategory.FishAndMeat, MeasureUnit.Kg),
        ("Beef", ItemCategory.FishAndMeat, MeasureUnit.Kg),
        ("Fish (Rui)", ItemCategory.FishAndMeat, MeasureUnit.Kg),
        ("Fish (Pangas)", ItemCategory.FishAndMeat, MeasureUnit.Kg),
        ("Fish (Tilapia)", ItemCategory.FishAndMeat, MeasureUnit.Kg),
        ("Eggs", ItemCategory.FishAndMeat, MeasureUnit.Dozen),
        ("Salt", ItemCategory.Spices, MeasureUnit.Kg),
        ("Turmeric powder", ItemCategory.Spices, MeasureUnit.Kg),
        ("Chili powder", ItemCategory.Spices, MeasureUnit.Kg),
        ("Cumin powder", ItemCategory.Spices, MeasureUnit.Kg),
        ("Coriander powder", ItemCategory.Spices, MeasureUnit.Kg),
        ("Garam masala", ItemCategory.Spices, MeasureUnit.Kg),
        ("Rice", ItemCategory.Grocery, MeasureUnit.Kg),
        ("Lentils (dal)", ItemCategory.Grocery, MeasureUnit.Kg),
        ("Soybean oil", ItemCategory.Grocery, MeasureUnit.Litre),
        ("Mustard oil", ItemCategory.Grocery, MeasureUnit.Litre),
        ("Sugar", ItemCategory.Grocery, MeasureUnit.Kg),
        ("Flour (atta)", ItemCategory.Grocery, MeasureUnit.Kg),
        ("Tea leaves", ItemCategory.Grocery, MeasureUnit.Kg),
        ("Biscuits", ItemCategory.Snacks, MeasureUnit.Piece),
        ("Puffed rice (muri)", ItemCategory.Snacks, MeasureUnit.Kg),
        ("Bread", ItemCategory.Snacks, MeasureUnit.Piece),
        ("Gas cylinder", ItemCategory.Others, MeasureUnit.Piece),
        ("Dishwashing soap", ItemCategory.Others, MeasureUnit.Piece),
    ];

    private DateTime NowUtc => timeProvider.GetUtcNow().UtcDateTime;

    /// <summary>The catalog, grouped by category then name, with each item's last approved unit price.</summary>
    public async Task<IReadOnlyList<CatalogItemResponse>> ListAsync(
        Guid userId,
        Guid messId,
        bool includeArchived,
        CancellationToken cancellationToken = default)
    {
        var mess = await messRepository.GetRequiredAsync(messId, cancellationToken);
        MessAccess.RequireActiveMember(mess, userId);

        var items = await catalogRepository.ListAsync(messId, cancellationToken);
        var lastPrices = await GetLastPricesAsync(messId, cancellationToken);

        return items
            .Where(i => includeArchived || !i.IsArchived)
            .OrderBy(i => i.Category)
            .ThenBy(i => i.Name)
            .Select(i => ToResponse(i, lastPrices))
            .ToList();
    }

    /// <summary>
    /// Every item name the mess already uses, for suggestions while typing a bazar line, so the
    /// same item is not spelled two ways ("Rice" / "rice" / "Rice "). Active catalog items come
    /// first-hand; names from approved bazar lines of the last year are added when no catalog
    /// item has the same name (ignoring case). Sorted by name. Any active member may read it.
    /// </summary>
    public async Task<IReadOnlyList<ItemNameSuggestion>> ListItemNamesAsync(
        Guid userId,
        Guid messId,
        CancellationToken cancellationToken = default)
    {
        var mess = await messRepository.GetRequiredAsync(messId, cancellationToken);
        MessAccess.RequireActiveMember(mess, userId);

        var suggestions = (await catalogRepository.ListAsync(messId, cancellationToken))
            .Where(i => !i.IsArchived)
            .Select(i => new ItemNameSuggestion(i.Name, i.Category, i.BaseUnit, i.Id))
            .ToList();
        var known = suggestions.Select(s => s.Name).ToHashSet(StringComparer.OrdinalIgnoreCase);

        var since = LocalTime.Today(timeProvider).AddDays(-ItemNameLookbackDays);
        var usedLines = (await bazarRepository.ListApprovedSinceAsync(messId, since, cancellationToken))
            .OrderByDescending(e => e.Date)
            .ThenByDescending(e => e.CreatedAtUtc)
            .SelectMany(e => e.Lines)
            .Where(l => l.ItemId is null);

        // Newest first, so a name keeps the spelling, category and unit it was used with most recently.
        foreach (var line in usedLines)
        {
            var name = line.ItemName.Trim();
            if (name.Length > 0 && known.Add(name))
            {
                suggestions.Add(new ItemNameSuggestion(name, line.Category, line.Unit, null));
            }
        }

        return suggestions.OrderBy(s => s.Name, StringComparer.OrdinalIgnoreCase).ToList();
    }

    /// <summary>Adds an item (Manager only). Names must be unique in the mess, ignoring case.</summary>
    public async Task<CatalogItemResponse> AddAsync(
        Guid userId,
        Guid messId,
        CatalogItemRequest request,
        CancellationToken cancellationToken = default)
    {
        var mess = await messRepository.GetRequiredAsync(messId, cancellationToken);
        MessAccess.RequireManager(mess, userId);

        await EnsureUniqueNameAsync(messId, request.Name, null, cancellationToken);

        var item = CatalogItem.Create(messId, request.Name, request.Category, request.BaseUnit);
        catalogRepository.Add(item);
        Audit(item, userId, "CatalogItemAdded", null, Describe(item));

        await catalogRepository.SaveChangesAsync(cancellationToken);
        return ToResponse(item, []);
    }

    /// <summary>Renames or re-categorises an item (Manager only). Past bazar lines keep their old name.</summary>
    public Task<CatalogItemResponse> UpdateAsync(
        Guid userId,
        Guid messId,
        Guid itemId,
        CatalogItemRequest request,
        CancellationToken cancellationToken = default) =>
        ChangeAsync(userId, messId, itemId, "CatalogItemUpdated", async item =>
        {
            await EnsureUniqueNameAsync(messId, request.Name, item.Id, cancellationToken);
            item.Update(request.Name, request.Category, request.BaseUnit);
        }, cancellationToken);

    /// <summary>Hides an item from the picker (Manager only).</summary>
    public Task<CatalogItemResponse> ArchiveAsync(Guid userId, Guid messId, Guid itemId, CancellationToken cancellationToken = default) =>
        ChangeAsync(userId, messId, itemId, "CatalogItemArchived", item =>
        {
            item.Archive();
            return Task.CompletedTask;
        }, cancellationToken);

    /// <summary>Brings an archived item back (Manager only).</summary>
    public Task<CatalogItemResponse> RestoreAsync(Guid userId, Guid messId, Guid itemId, CancellationToken cancellationToken = default) =>
        ChangeAsync(userId, messId, itemId, "CatalogItemRestored", item =>
        {
            item.Restore();
            return Task.CompletedTask;
        }, cancellationToken);

    /// <summary>
    /// Adds any of the <see cref="DefaultItems"/> the mess does not have yet (Manager only).
    /// Safe to call more than once.
    /// </summary>
    /// <returns>The items that were added.</returns>
    public async Task<IReadOnlyList<CatalogItemResponse>> AddDefaultsAsync(
        Guid userId,
        Guid messId,
        CancellationToken cancellationToken = default)
    {
        var mess = await messRepository.GetRequiredAsync(messId, cancellationToken);
        MessAccess.RequireManager(mess, userId);

        var existing = (await catalogRepository.ListAsync(messId, cancellationToken))
            .Select(i => i.Name)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        var added = DefaultItems
            .Where(d => !existing.Contains(d.Name))
            .Select(d => CatalogItem.Create(messId, d.Name, d.Category, d.Unit))
            .ToList();

        foreach (var item in added)
        {
            catalogRepository.Add(item);
        }

        if (added.Count > 0)
        {
            auditLog.Add(AuditLog.Record(
                messId, userId, nameof(CatalogItem), Guid.Empty, "CatalogDefaultsAdded", null, $"{added.Count} items", NowUtc));
        }

        await catalogRepository.SaveChangesAsync(cancellationToken);
        return added.Select(i => ToResponse(i, [])).ToList();
    }

    /// <summary>Shared Manager flow: load, check, change, log, save.</summary>
    private async Task<CatalogItemResponse> ChangeAsync(
        Guid userId,
        Guid messId,
        Guid itemId,
        string action,
        Func<CatalogItem, Task> change,
        CancellationToken cancellationToken)
    {
        var mess = await messRepository.GetRequiredAsync(messId, cancellationToken);
        MessAccess.RequireManager(mess, userId);

        var item = await catalogRepository.FindByIdAsync(itemId, cancellationToken);
        if (item is null || item.MessId != messId)
        {
            throw new NotFoundException("Item not found in this mess's catalog.");
        }

        var before = Describe(item);
        await change(item);
        Audit(item, userId, action, before, Describe(item));

        await catalogRepository.SaveChangesAsync(cancellationToken);
        return ToResponse(item, await GetLastPricesAsync(messId, cancellationToken));
    }

    private async Task EnsureUniqueNameAsync(Guid messId, string name, Guid? exceptItemId, CancellationToken cancellationToken)
    {
        var items = await catalogRepository.ListAsync(messId, cancellationToken);
        var clash = items.Any(i =>
            i.Id != exceptItemId && string.Equals(i.Name, name?.Trim(), StringComparison.OrdinalIgnoreCase));

        if (clash)
        {
            throw new DomainException($"The catalog already has an item called '{name?.Trim()}'.");
        }
    }

    /// <summary>
    /// The unit price from each item's most recent approved purchase (FR-BAZ-05), so members
    /// can spot an unusual price while entering bazar.
    /// </summary>
    private async Task<Dictionary<Guid, decimal>> GetLastPricesAsync(Guid messId, CancellationToken cancellationToken)
    {
        var since = LocalTime.Today(timeProvider).AddDays(-LastPriceLookbackDays);
        var entries = await bazarRepository.ListApprovedSinceAsync(messId, since, cancellationToken);

        return entries
            .OrderBy(e => e.Date)
            .ThenBy(e => e.CreatedAtUtc)
            .SelectMany(e => e.Lines)
            .Where(l => l.ItemId is not null)
            .GroupBy(l => l.ItemId!.Value)
            .ToDictionary(g => g.Key, g => g.Last().UnitPrice);
    }

    private void Audit(CatalogItem item, Guid userId, string action, string? before, string? after) =>
        auditLog.Add(AuditLog.Record(item.MessId, userId, nameof(CatalogItem), item.Id, action, before, after, NowUtc));

    private static string Describe(CatalogItem item) =>
        $"{item.Name} ({item.Category}, {item.BaseUnit}){(item.IsArchived ? ", archived" : string.Empty)}";

    private static CatalogItemResponse ToResponse(CatalogItem item, Dictionary<Guid, decimal> lastPrices) => new(
        item.Id,
        item.Name,
        item.Category,
        item.BaseUnit,
        item.IsArchived,
        lastPrices.TryGetValue(item.Id, out var price) ? price : null);
}
