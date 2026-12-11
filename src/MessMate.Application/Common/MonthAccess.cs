using MessMate.Application.Common.Interfaces;
using MessMate.Domain.Entities;

namespace MessMate.Application.Common;

/// <summary>Shared helper: months open automatically the first time something is recorded in them.</summary>
internal static class MonthAccess
{
    /// <summary>Returns the mess's month, opening it if it does not exist yet.</summary>
    public static async Task<MonthPeriod> GetOrOpenAsync(
        this IMonthRepository months,
        Guid messId,
        int year,
        int month,
        CancellationToken cancellationToken)
    {
        var existing = await months.FindAsync(messId, year, month, cancellationToken);
        if (existing is not null)
        {
            return existing;
        }

        var opened = MonthPeriod.Open(messId, year, month);
        months.Add(opened);
        return opened;
    }
}
