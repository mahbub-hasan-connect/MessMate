using MessMate.Domain.Common;

namespace MessMate.Domain.Entities;

/// <summary>
/// Which meals a member takes on one day, plus guest meals charged to them (FR-MEAL-01, FR-MEAL-02).
/// Breakfast, lunch and dinner each count as one meal.
/// </summary>
/// <param name="Breakfast">Takes breakfast.</param>
/// <param name="Lunch">Takes lunch.</param>
/// <param name="Dinner">Takes dinner.</param>
/// <param name="GuestMeals">Extra meals for guests, charged to this member.</param>
public sealed record MealSelection(bool Breakfast, bool Lunch, bool Dinner, int GuestMeals)
{
    /// <summary>Most guest meals one member can add for one day.</summary>
    public const int MaxGuestMeals = 20;

    /// <summary>
    /// What every member gets on a day they have not changed: all three meals, no guests.
    /// Meals are "on by default" — members only act to turn them off.
    /// </summary>
    public static MealSelection Default { get; } = new(true, true, true, 0);

    /// <summary>All meals off, no guests.</summary>
    public static MealSelection Off { get; } = new(false, false, false, 0);

    /// <summary>Total meals charged for the day, including guests.</summary>
    public int Total => (Breakfast ? 1 : 0) + (Lunch ? 1 : 0) + (Dinner ? 1 : 0) + GuestMeals;

    /// <summary>Checks the selection follows the rules and returns it, so calls can be chained.</summary>
    /// <exception cref="DomainException">When the guest meal count is out of range.</exception>
    public MealSelection EnsureValid()
    {
        if (GuestMeals is < 0 or > MaxGuestMeals)
        {
            throw new DomainException($"Guest meals must be between 0 and {MaxGuestMeals}.");
        }

        return this;
    }

    /// <summary>Short text for the audit log, for example "B1 L1 D0 G2".</summary>
    public override string ToString() =>
        $"B{(Breakfast ? 1 : 0)} L{(Lunch ? 1 : 0)} D{(Dinner ? 1 : 0)} G{GuestMeals}";
}
