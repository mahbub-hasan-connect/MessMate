using System.ComponentModel.DataAnnotations;
using MessMate.Domain.Entities;
using MessMate.Domain.Enums;

namespace MessMate.Application.Features.Bazar;

// Request and response shapes for the catalog and bazar endpoints.

/// <summary>Add or edit a catalog item (Manager only).</summary>
/// <param name="Name">For example "Rice".</param>
/// <param name="Category">Vegetables, FishAndMeat, Spices, Grocery, Snacks or Others.</param>
/// <param name="BaseUnit">Kg, Litre, Piece or Dozen.</param>
public sealed record CatalogItemRequest([Required] string Name, ItemCategory Category, MeasureUnit BaseUnit);

/// <summary>A catalog item, with the last approved price paid per base unit (FR-BAZ-05).</summary>
public sealed record CatalogItemResponse(
    Guid ItemId,
    string Name,
    ItemCategory Category,
    MeasureUnit BaseUnit,
    bool IsArchived,
    decimal? LastUnitPrice);

/// <summary>
/// An item name to suggest while typing a bazar line: a catalog item (with <c>ItemId</c>)
/// or a name already used on an approved bazar line (no <c>ItemId</c>).
/// </summary>
/// <param name="Name">The name, spelled as the mess already uses it.</param>
/// <param name="Category">Its category.</param>
/// <param name="Unit">Its base unit (catalog) or the unit last bought in.</param>
/// <param name="ItemId">The catalog item, or null for a name only used as a custom item.</param>
public sealed record ItemNameSuggestion(string Name, ItemCategory Category, MeasureUnit Unit, Guid? ItemId);

/// <summary>
/// One line of a bazar entry. Pick a catalog item (<c>ItemId</c>) or type a one-off
/// <c>CustomItemName</c>. Give either <c>UnitPrice</c> (per base unit, e.g. per kg) or
/// <c>LineTotal</c> (what the memo shows), not both.
/// </summary>
/// <param name="ItemId">The catalog item, or null for a custom item.</param>
/// <param name="CustomItemName">Name of a one-off item not in the catalog.</param>
/// <param name="CustomCategory">Category of the custom item (default Others).</param>
/// <param name="Quantity">Amount bought, e.g. 500.</param>
/// <param name="Unit">Unit of the amount: Kg, Gram, Litre, Millilitre, Piece or Dozen.</param>
/// <param name="UnitPrice">Price per base unit (e.g. ৳40 per kg).</param>
/// <param name="LineTotal">Total paid for this line (e.g. ৳80).</param>
public sealed record BazarLineRequest(
    Guid? ItemId,
    string? CustomItemName,
    ItemCategory? CustomCategory,
    decimal Quantity,
    MeasureUnit Unit,
    decimal? UnitPrice,
    decimal? LineTotal);

/// <summary>Record a new bazar entry.</summary>
/// <param name="BuyerMemberId">Who bought; leave empty for yourself (others: Manager or Bazar permission).</param>
/// <param name="Date">Purchase day, today or earlier in an open month.</param>
/// <param name="Note">Optional note.</param>
/// <param name="Lines">The items bought (1–100).</param>
public sealed record CreateBazarRequest(
    Guid? BuyerMemberId,
    DateOnly Date,
    string? Note,
    [Required] IReadOnlyList<BazarLineRequest> Lines);

/// <summary>Replace an entry's date, note and lines. Edits by anyone but the Manager send it back for approval.</summary>
/// <param name="Date">Purchase day, in the same month as before.</param>
/// <param name="Note">Optional note.</param>
/// <param name="Lines">The items bought (1–100).</param>
public sealed record UpdateBazarRequest(
    DateOnly Date,
    string? Note,
    [Required] IReadOnlyList<BazarLineRequest> Lines);

/// <summary>The Manager's decision note (required when rejecting).</summary>
/// <param name="Note">Reason or comment.</param>
public sealed record BazarDecisionRequest(string? Note);

/// <summary>One calculated bazar line.</summary>
public sealed record BazarLineResponse(
    Guid? ItemId,
    string ItemName,
    ItemCategory Category,
    decimal Quantity,
    MeasureUnit Unit,
    decimal BaseQuantity,
    MeasureUnit BaseUnit,
    decimal UnitPrice,
    decimal LineTotal)
{
    internal static BazarLineResponse From(BazarLine line) => new(
        line.ItemId, line.ItemName, line.Category, line.Quantity, line.Unit,
        line.BaseQuantity, line.BaseUnit, line.UnitPrice, line.LineTotal);
}

/// <summary>A bazar entry with its lines and status.</summary>
public sealed record BazarEntryResponse(
    Guid EntryId,
    Guid BuyerMemberId,
    string BuyerName,
    DateOnly Date,
    BazarStatus Status,
    decimal Total,
    string? Note,
    string? DecisionNote,
    IReadOnlyList<BazarLineResponse> Lines)
{
    internal static BazarEntryResponse From(BazarEntry entry, string buyerName) => new(
        entry.Id,
        entry.BuyerMemberId,
        buyerName,
        entry.Date,
        entry.Status,
        entry.Total,
        entry.Note,
        entry.DecisionNote,
        entry.Lines.Select(BazarLineResponse.From).ToList());
}

/// <summary>
/// A month's bazar list. Only <c>ApprovedTotal</c> counts in the meal rate;
/// <c>PendingTotal</c> is still waiting for the Manager.
/// </summary>
public sealed record BazarMonthResponse(
    int Year,
    int Month,
    decimal ApprovedTotal,
    decimal PendingTotal,
    IReadOnlyList<BazarEntryResponse> Entries);
