using MessMate.Domain.Common;

namespace MessMate.Domain.Entities;

/// <summary>
/// How many meals a member had on one day, entered by hand (a "custom" count).
/// </summary>
/// <remarks>
/// Days with no entry count as the mess's <see cref="Mess.AutoMealsPerDay"/> (0 when the
/// optional auto count is off). A stored entry always wins over the auto count, so only
/// the days somebody actually entered are stored, not every member × every day.
/// </remarks>
public sealed class MealEntry : BaseEntity
{
    /// <summary>Most meals one member can have on one day.</summary>
    public const int MaxMealsPerDay = 10;

    // Required by EF Core to rebuild the object from the database.
    private MealEntry()
    {
    }

    /// <summary>The mess, stored here too so a month's meals can be read in one query.</summary>
    public Guid MessId { get; private set; }

    /// <summary>The member whose meals these are.</summary>
    public Guid MessMemberId { get; private set; }

    /// <summary>The month this day belongs to.</summary>
    public Guid MonthPeriodId { get; private set; }

    /// <summary>The day (local date in the mess).</summary>
    public DateOnly Date { get; private set; }

    /// <summary>Number of meals that day (0 to <see cref="MaxMealsPerDay"/>, in steps of 0.5, e.g. 1.5).</summary>
    public decimal Count { get; private set; }

    /// <summary>Checks a meal count is in range and returns it, so calls can be chained.</summary>
    /// <exception cref="DomainException">When the count is below 0, above <see cref="MaxMealsPerDay"/> or not a whole or half meal.</exception>
    public static decimal EnsureValidCount(decimal count)
    {
        if (count is < 0 or > MaxMealsPerDay)
        {
            throw new DomainException($"Meals per day must be between 0 and {MaxMealsPerDay}.");
        }

        if (count * 2 != decimal.Truncate(count * 2))
        {
            throw new DomainException("Meals per day can be whole or half meals only, e.g. 1, 1.5 or 2.");
        }

        return count;
    }

    /// <summary>Records a member's meal count for a day in an open month.</summary>
    public static MealEntry Create(Guid messMemberId, MonthPeriod month, DateOnly date, decimal count)
    {
        ArgumentNullException.ThrowIfNull(month);
        month.EnsureOpen();

        if (!month.Contains(date))
        {
            throw new DomainException("The date does not belong to the given month.");
        }

        return new MealEntry
        {
            MessId = month.MessId,
            MessMemberId = messMemberId,
            MonthPeriodId = month.Id,
            Date = date,
            Count = EnsureValidCount(count)
        };
    }

    /// <summary>Changes the day's meal count. The month must still be open.</summary>
    public void Change(MonthPeriod month, decimal count)
    {
        ArgumentNullException.ThrowIfNull(month);

        if (month.Id != MonthPeriodId)
        {
            throw new DomainException("The month does not match this meal entry.");
        }

        month.EnsureOpen();
        Count = EnsureValidCount(count);
    }
}
