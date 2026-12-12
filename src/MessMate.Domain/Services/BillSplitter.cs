namespace MessMate.Domain.Services;

/// <summary>
/// Splits a shared bill equally among the members who lived in the mess that month.
/// Pure maths, no database, so it is easy to test.
/// </summary>
public static class BillSplitter
{
    /// <summary>
    /// Each resident's equal share of <paramref name="amount"/>, rounded to 2 decimals
    /// (half away from zero, e.g. 1000 ÷ 3 = 333.33 each).
    /// </summary>
    /// <param name="amount">The bill's total amount.</param>
    /// <param name="residentMemberIds">The members who lived in the mess that month.</param>
    /// <returns>Share per member; empty when nobody lived there.</returns>
    public static IReadOnlyDictionary<Guid, decimal> SplitEqually(decimal amount, IEnumerable<Guid> residentMemberIds)
    {
        ArgumentNullException.ThrowIfNull(residentMemberIds);

        var residents = residentMemberIds.Distinct().ToList();
        if (residents.Count == 0)
        {
            return new Dictionary<Guid, decimal>();
        }

        var share = decimal.Round(amount / residents.Count, 2, MidpointRounding.AwayFromZero);
        return residents.ToDictionary(id => id, _ => share);
    }
}
