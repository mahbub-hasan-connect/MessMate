namespace MessMate.Domain.Services;

/// <summary>
/// Splits a shared bill equally among the members who lived in the mess that month.
/// Pure maths, no database, so it is easy to test.
/// </summary>
public static class BillSplitter
{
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
