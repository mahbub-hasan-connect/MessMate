using MessMate.Domain.Common;
using MessMate.Domain.Enums;

namespace MessMate.Domain.Entities;

/// <summary>
/// What a member typed for one bazar line, before it is checked and calculated.
/// Give either <paramref name="UnitPrice"/> (per base unit, e.g. ৳40 per kg) or
/// <paramref name="LineTotal"/> (what the memo shows for the line, e.g. ৳80) — not both.
/// </summary>
/// <param name="ItemId">The catalog item, or null for a one-off custom item.</param>
/// <param name="ItemName">Item name (copied from the catalog, or the custom name).</param>
/// <param name="Category">Item category.</param>
/// <param name="Quantity">Amount bought, in <paramref name="Unit"/>.</param>
/// <param name="Unit">Unit the amount was entered in.</param>
/// <param name="BaseUnit">The item's base unit the amount is converted to.</param>
/// <param name="UnitPrice">Price per base unit, if known.</param>
/// <param name="LineTotal">Total paid for the line, if known.</param>
public sealed record BazarLineDraft(
    Guid? ItemId,
    string ItemName,
    ItemCategory Category,
    decimal Quantity,
    MeasureUnit Unit,
    MeasureUnit BaseUnit,
    decimal? UnitPrice,
    decimal? LineTotal);

/// <summary>
/// One line of a bazar entry: item, quantity, price and total (FR-BAZ-03/04/06/10).
/// The item name and category are copied in, so renaming a catalog item later does not
/// rewrite history.
/// </summary>
public sealed class BazarLine : BaseEntity
{
    /// <summary>Most items one line can be for.</summary>
    public const decimal MaxQuantity = 10_000m;

    // Required by EF Core to rebuild the object from the database.
    private BazarLine()
    {
    }

    /// <summary>The bazar entry this line belongs to.</summary>
    public Guid BazarEntryId { get; private set; }

    /// <summary>The catalog item, or null for a one-off custom item.</summary>
    public Guid? ItemId { get; private set; }

    /// <summary>Item name at the time of purchase.</summary>
    public string ItemName { get; private set; } = string.Empty;

    /// <summary>Item category at the time of purchase.</summary>
    public ItemCategory Category { get; private set; }

    /// <summary>Amount as entered, e.g. 500.</summary>
    public decimal Quantity { get; private set; }

    /// <summary>Unit as entered, e.g. Gram.</summary>
    public MeasureUnit Unit { get; private set; }

    /// <summary>Amount in the base unit, e.g. 0.5 (kg). Used for consumption totals.</summary>
    public decimal BaseQuantity { get; private set; }

    /// <summary>The base unit, e.g. Kg.</summary>
    public MeasureUnit BaseUnit { get; private set; }

    /// <summary>Price per base unit, e.g. ৳40 per kg. Used for the "last price" hint.</summary>
    public decimal UnitPrice { get; private set; }

    /// <summary>Amount paid for this line.</summary>
    public decimal LineTotal { get; private set; }

    /// <summary>Checks a draft and calculates the missing price or total.</summary>
    internal static BazarLine Create(Guid bazarEntryId, BazarLineDraft draft)
    {
        ArgumentNullException.ThrowIfNull(draft);

        var name = Guard.Required(draft.ItemName, "Item name", CatalogItem.NameMaxLength);

        // FR-BAZ-10: quantity and unit are mandatory; a price-only line is rejected.
        if (draft.Quantity is <= 0 or > MaxQuantity)
        {
            throw new DomainException($"Quantity for '{name}' must be more than 0.");
        }

        if (!Enum.IsDefined(draft.Unit) || !Enum.IsDefined(draft.Category) || !Units.IsBaseUnit(draft.BaseUnit))
        {
            throw new DomainException($"Invalid unit or category for '{name}'.");
        }

        if (draft.UnitPrice.HasValue == draft.LineTotal.HasValue)
        {
            throw new DomainException($"Give either the unit price or the line total for '{name}', not both.");
        }

        var baseQuantity = Units.ToBase(draft.Quantity, draft.Unit, draft.BaseUnit);
        if (baseQuantity <= 0)
        {
            throw new DomainException($"Quantity for '{name}' is too small.");
        }

        decimal unitPrice;
        decimal lineTotal;
        if (draft.UnitPrice is { } price)
        {
            unitPrice = Guard.NotNegative(price, "Unit price");
            lineTotal = Math.Round(baseQuantity * unitPrice, 2);
        }
        else
        {
            lineTotal = Guard.NotNegative(draft.LineTotal!.Value, "Line total");
            unitPrice = Math.Round(lineTotal / baseQuantity, 2);
        }

        return new BazarLine
        {
            BazarEntryId = bazarEntryId,
            ItemId = draft.ItemId,
            ItemName = name,
            Category = draft.Category,
            Quantity = draft.Quantity,
            Unit = draft.Unit,
            BaseQuantity = baseQuantity,
            BaseUnit = draft.BaseUnit,
            UnitPrice = unitPrice,
            LineTotal = lineTotal
        };
    }
}
