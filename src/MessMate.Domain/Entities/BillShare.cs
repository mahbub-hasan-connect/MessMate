using MessMate.Domain.Common;

namespace MessMate.Domain.Entities;

/// <summary>A custom amount one member pays of a bill, typed by the Manager.</summary>
/// <param name="MemberId">The member.</param>
/// <param name="Amount">What they pay of this bill (0 or more).</param>
public sealed record BillShareDraft(Guid MemberId, decimal Amount);

/// <summary>
/// A fixed (custom) share of one bill for one member, e.g. ৳6,000 of a ৳20,000 flat rent for
/// the room with the attached bathroom. Members without a fixed share split the rest equally.
/// </summary>
public sealed class BillShare : BaseEntity
{
    // Required by EF Core to rebuild the object from the database.
    private BillShare()
    {
    }

    /// <summary>The bill.</summary>
    public Guid BillId { get; private set; }

    /// <summary>The member who pays this fixed amount.</summary>
    public Guid MessMemberId { get; private set; }

    /// <summary>The fixed amount in BDT.</summary>
    public decimal Amount { get; private set; }

    internal static BillShare Create(Guid billId, BillShareDraft draft) => new()
    {
        BillId = billId,
        MessMemberId = draft.MemberId,
        Amount = decimal.Round(Guard.NotNegative(draft.Amount, "Custom share"), 2)
    };
}
