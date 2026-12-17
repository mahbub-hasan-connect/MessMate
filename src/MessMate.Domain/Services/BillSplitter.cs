using MessMate.Domain.Common;

namespace MessMate.Domain.Services;

/// <summary>
/// Splits a shared bill among the members who lived in the mess that month: members with a
/// custom (fixed) amount pay that, everyone else shares the rest equally.
/// Pure maths, no database, so it is easy to test.
/// </summary>
public static class BillSplitter
{
    /// <summary>
    /// Each member's share of <paramref name="amount"/>. Members in <paramref name="fixedShares"/>
    /// pay their fixed amount; the remaining residents split what is left equally (see
    /// <see cref="SplitEqually"/>). The shares always add up to exactly the bill.
    /// </summary>
    /// <example>Rent ৳20,000, Alice fixed ৳6,000, Bob and Carol equal → 6,000 / 7,000 / 7,000.</example>
    /// <param name="amount">The bill's total.</param>
    /// <param name="residentMemberIds">Who lived in the mess that month, in a stable order.</param>
    /// <param name="fixedShares">Member → custom amount (may be empty).</param>
    /// <exception cref="DomainException">
    /// When the custom amounts are more than the bill, or when every resident has a custom amount
    /// and they do not add up to the bill (nobody would be left to pay the difference).
    /// </exception>
    public static IReadOnlyDictionary<Guid, decimal> Split(
        decimal amount,
        IEnumerable<Guid> residentMemberIds,
        IReadOnlyDictionary<Guid, decimal> fixedShares)
    {
        ArgumentNullException.ThrowIfNull(residentMemberIds);
        ArgumentNullException.ThrowIfNull(fixedShares);

        var fixedTotal = fixedShares.Values.Sum();
        var remainder = amount - fixedTotal;
        if (remainder < 0)
        {
            throw new DomainException($"The custom shares (৳{fixedTotal:0.00}) are more than the bill (৳{amount:0.00}).");
        }

        var others = residentMemberIds.Where(id => !fixedShares.ContainsKey(id)).Distinct().ToList();
        if (others.Count == 0 && remainder != 0)
        {
            throw new DomainException(
                $"Every member has a custom share, so the shares must add up to the bill (৳{amount:0.00}); they add up to ৳{fixedTotal:0.00}.");
        }

        var shares = new Dictionary<Guid, decimal>(fixedShares);
        foreach (var (id, share) in SplitEqually(remainder, others))
        {
            shares[id] = share;
        }

        return shares;
    }

    /// <summary>
    /// Each resident's equal share of <paramref name="amount"/> in whole paisa (2 decimals).
    /// The shares always add up to exactly the bill: when it does not divide evenly, the
    /// leftover paisa go one each to the first residents in the given order
    /// (e.g. 1000 ÷ 3 = 333.34, 333.33, 333.33), so no money is lost or invented.
    /// </summary>
    /// <param name="amount">The bill's total amount (0 or more).</param>
    /// <param name="residentMemberIds">The members who lived in the mess that month, in a stable order (the meal board's order: Manager first).</param>
    /// <returns>Share per member; empty when nobody lived there.</returns>
    public static IReadOnlyDictionary<Guid, decimal> SplitEqually(decimal amount, IEnumerable<Guid> residentMemberIds)
    {
        ArgumentNullException.ThrowIfNull(residentMemberIds);

        var residents = residentMemberIds.Distinct().ToList();
        if (residents.Count == 0)
        {
            return new Dictionary<Guid, decimal>();
        }

        // Work in paisa so the remainder is a whole number.
        var totalPaisa = decimal.Round(amount * 100, 0, MidpointRounding.AwayFromZero);
        var basePaisa = decimal.Floor(totalPaisa / residents.Count);
        var leftover = (int)(totalPaisa - (basePaisa * residents.Count));

        return residents
            .Select((id, index) => (id, paisa: basePaisa + (index < leftover ? 1 : 0)))
            .ToDictionary(x => x.id, x => x.paisa / 100m);
    }
}
