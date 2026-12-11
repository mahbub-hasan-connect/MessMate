using MessMate.Domain.Common;
using MessMate.Domain.Enums;

namespace MessMate.Domain.Entities;

/// <summary>
/// An item in a mess's bazar catalog, for example "Rice — Grocery — kg" (FR-BAZ-02).
/// Members pick from this list when entering bazar, which keeps names consistent so
/// monthly consumption ("rice 20 kg/month") can be added up later.
/// </summary>
public sealed class CatalogItem : BaseEntity
{
    /// <summary>Maximum length of an item name.</summary>
    public const int NameMaxLength = 80;

    // Required by EF Core to rebuild the object from the database.
    private CatalogItem()
    {
    }

    /// <summary>The mess this catalog belongs to; each mess manages its own list.</summary>
    public Guid MessId { get; private set; }

    /// <summary>Display name, unique within the mess.</summary>
    public string Name { get; private set; } = string.Empty;

    /// <summary>Which section of the bazar list the item appears in.</summary>
    public ItemCategory Category { get; private set; }

    /// <summary>The unit quantities are stored and totalled in (kg, litre, piece or dozen).</summary>
    public MeasureUnit BaseUnit { get; private set; }

    /// <summary>
    /// Archived items are hidden from the picker but kept, so old bazar entries still
    /// show their item (FR-BAZ-09). Items are never deleted.
    /// </summary>
    public bool IsArchived { get; private set; }

    /// <summary>Adds an item to a mess's catalog.</summary>
    public static CatalogItem Create(Guid messId, string name, ItemCategory category, MeasureUnit baseUnit)
    {
        var item = new CatalogItem { MessId = messId };
        item.Update(name, category, baseUnit);
        return item;
    }

    /// <summary>Changes the item's name, category or base unit.</summary>
    public void Update(string name, ItemCategory category, MeasureUnit baseUnit)
    {
        var validName = Guard.Required(name, "Item name", NameMaxLength);

        if (!Enum.IsDefined(category))
        {
            throw new DomainException("Unknown item category.");
        }

        if (!Units.IsBaseUnit(baseUnit))
        {
            throw new DomainException("An item's unit must be kg, litre, piece or dozen.");
        }

        Name = validName;
        Category = category;
        BaseUnit = baseUnit;
    }

    /// <summary>Hides the item from the picker.</summary>
    public void Archive() => IsArchived = true;

    /// <summary>Shows an archived item in the picker again.</summary>
    public void Restore() => IsArchived = false;
}
