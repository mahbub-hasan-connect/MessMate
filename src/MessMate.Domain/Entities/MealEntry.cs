using MessMate.Domain.Common;

namespace MessMate.Domain.Entities;

/// <summary>
/// A member's meals for one day, stored only when the day differs from the default
/// (all three meals on, no guests) — for example after turning meals off or adding guests.
/// </summary>
/// <remarks>
/// Days with no entry count as <see cref="MealSelection.Default"/>. This keeps the table
/// small: in a normal month only the changed days are stored, not every member × every day.
/// </remarks>
public sealed class MealEntry : BaseEntity
{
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

    /// <summary>Takes breakfast.</summary>
    public bool Breakfast { get; private set; }

    /// <summary>Takes lunch.</summary>
    public bool Lunch { get; private set; }

    /// <summary>Takes dinner.</summary>
    public bool Dinner { get; private set; }

    /// <summary>Guest meals charged to this member.</summary>
    public int GuestMeals { get; private set; }

    /// <summary>The day's meals as a value object.</summary>
    public MealSelection Selection => new(Breakfast, Lunch, Dinner, GuestMeals);

    /// <summary>Records a member's meals for a day in an open month.</summary>
    public static MealEntry Create(Guid messMemberId, MonthPeriod month, DateOnly date, MealSelection selection)
    {
        ArgumentNullException.ThrowIfNull(month);
        month.EnsureOpen();

        if (!month.Contains(date))
        {
            throw new DomainException("The date does not belong to the given month.");
        }

        var entry = new MealEntry
        {
            MessId = month.MessId,
            MessMemberId = messMemberId,
            MonthPeriodId = month.Id,
            Date = date
        };

        entry.Apply(selection);
        return entry;
    }

    /// <summary>Changes the day's meals. The month must still be open.</summary>
    public void Change(MonthPeriod month, MealSelection selection)
    {
        ArgumentNullException.ThrowIfNull(month);

        if (month.Id != MonthPeriodId)
        {
            throw new DomainException("The month does not match this meal entry.");
        }

        month.EnsureOpen();
        Apply(selection);
    }

    private void Apply(MealSelection selection)
    {
        ArgumentNullException.ThrowIfNull(selection);
        selection.EnsureValid();

        Breakfast = selection.Breakfast;
        Lunch = selection.Lunch;
        Dinner = selection.Dinner;
        GuestMeals = selection.GuestMeals;
    }
}
