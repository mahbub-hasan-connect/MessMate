using MessMate.Domain.Common;
using MessMate.Domain.Enums;

namespace MessMate.Domain.Entities;

/// <summary>
/// One calendar month of a mess's accounts. Meals, bazar and deposits all belong to a
/// month, and once the Manager closes it the numbers become final.
/// </summary>
/// <remarks>
/// Months are opened automatically the first time something is recorded in them.
/// Closing (with the final meal rate) is added in the calculation module.
/// </remarks>
public sealed class MonthPeriod : BaseEntity
{
    // Required by EF Core to rebuild the object from the database.
    private MonthPeriod()
    {
    }

    /// <summary>The mess this month belongs to.</summary>
    public Guid MessId { get; private set; }

    /// <summary>Calendar year, for example 2026.</summary>
    public int Year { get; private set; }

    /// <summary>Calendar month, 1 (January) to 12 (December).</summary>
    public int Month { get; private set; }

    /// <summary>Open (still changing) or Closed (final).</summary>
    public MonthStatus Status { get; private set; }

    /// <summary>The final cost per meal, set when the month is closed.</summary>
    public decimal? MealRate { get; private set; }

    /// <summary>When the month was closed (UTC).</summary>
    public DateTime? ClosedAtUtc { get; private set; }

    /// <summary>First day of the month.</summary>
    public DateOnly FirstDay => new(Year, Month, 1);

    /// <summary>Last day of the month.</summary>
    public DateOnly LastDay => FirstDay.AddMonths(1).AddDays(-1);

    /// <summary>Opens a new month for a mess.</summary>
    public static MonthPeriod Open(Guid messId, int year, int month)
    {
        if (year is < 2000 or > 2100 || month is < 1 or > 12)
        {
            throw new DomainException("Invalid month.");
        }

        return new MonthPeriod
        {
            MessId = messId,
            Year = year,
            Month = month,
            Status = MonthStatus.Open
        };
    }

    /// <summary>Checks whether a date falls inside this month.</summary>
    public bool Contains(DateOnly date) => date.Year == Year && date.Month == Month;

    /// <summary>Throws when the month is closed, so nothing in it can be changed any more.</summary>
    public void EnsureOpen()
    {
        if (Status == MonthStatus.Closed)
        {
            throw new DomainException($"{FirstDay:MMMM yyyy} is closed, so its records can no longer be changed.");
        }
    }

    /// <summary>
    /// Closes the month after settlement. From now on its meals, bazar and deposits
    /// cannot change, and the meal rate is fixed.
    /// </summary>
    /// <param name="mealRate">The final meal rate (BDT per meal).</param>
    /// <param name="nowUtc">The current time (UTC).</param>
    public void Close(decimal mealRate, DateTime nowUtc)
    {
        EnsureOpen();

        MealRate = Guard.NotNegative(mealRate, "Meal rate");
        Status = MonthStatus.Closed;
        ClosedAtUtc = nowUtc;
    }
}
