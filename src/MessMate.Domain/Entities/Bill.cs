using MessMate.Domain.Common;
using MessMate.Domain.Enums;

namespace MessMate.Domain.Entities;

/// <summary>
/// A shared bill of the mess for one month (electricity, gas, cook, Eid bonus, ...).
/// It is split equally among the members who lived in the mess that month
/// (see <see cref="Services.BillSplitter"/>) and is kept separate from the meal account.
/// </summary>
public sealed class Bill : BaseEntity
{
    /// <summary>Maximum length of the note.</summary>
    public const int NoteMaxLength = 200;

    /// <summary>Largest single bill accepted, to catch typing mistakes (an extra zero).</summary>
    public const decimal MaxAmount = 1_000_000m;

    // Required by EF Core to rebuild the object from the database.
    private Bill()
    {
    }

    /// <summary>The mess the bill belongs to.</summary>
    public Guid MessId { get; private set; }

    /// <summary>The month the bill counts for.</summary>
    public Guid MonthPeriodId { get; private set; }

    /// <summary>What kind of bill it is.</summary>
    public BillCategory Category { get; private set; }

    /// <summary>Total amount in BDT, for the whole mess.</summary>
    public decimal Amount { get; private set; }

    /// <summary>The day the bill was paid or recorded (inside the month).</summary>
    public DateOnly Date { get; private set; }

    /// <summary>Optional note, for example "DESCO meter 2".</summary>
    public string? Note { get; private set; }

    /// <summary>The user (Manager) who recorded it.</summary>
    public Guid RecordedByUserId { get; private set; }

    /// <summary>Records a bill inside an open month.</summary>
    public static Bill Record(
        MonthPeriod month,
        BillCategory category,
        decimal amount,
        DateOnly date,
        string? note,
        Guid recordedByUserId)
    {
        ArgumentNullException.ThrowIfNull(month);
        month.EnsureOpen();

        if (!Enum.IsDefined(category))
        {
            throw new DomainException("Unknown bill category.");
        }

        if (!month.Contains(date))
        {
            throw new DomainException($"The date must be in {month.FirstDay:MMMM yyyy}.");
        }

        if (amount <= 0 || amount > MaxAmount)
        {
            throw new DomainException($"Bill amount must be more than 0 and at most {MaxAmount:0}.");
        }

        return new Bill
        {
            MessId = month.MessId,
            MonthPeriodId = month.Id,
            Category = category,
            Amount = decimal.Round(amount, 2),
            Date = date,
            Note = Guard.Optional(note, "Note", NoteMaxLength),
            RecordedByUserId = recordedByUserId
        };
    }

    /// <summary>Checks that the bill can still be removed (its month must be open).</summary>
    public void EnsureCanBeRemoved(MonthPeriod month)
    {
        ArgumentNullException.ThrowIfNull(month);

        if (month.Id != MonthPeriodId)
        {
            throw new DomainException("The month does not match this bill.");
        }

        month.EnsureOpen();
    }
}
