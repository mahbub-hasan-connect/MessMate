using MessMate.Domain.Common;

namespace MessMate.Domain.Entities;

/// <summary>
/// Money a member gave to the mess meal fund. At month end, a member's total deposit
/// is compared with their meal cost to find who owes money and who gets money back.
/// </summary>
public sealed class Deposit : BaseEntity
{
    /// <summary>Maximum length of the note.</summary>
    public const int NoteMaxLength = 200;

    /// <summary>Largest single deposit accepted, to catch typing mistakes (an extra zero).</summary>
    public const decimal MaxAmount = 100_000m;

    // Required by EF Core to rebuild the object from the database.
    private Deposit()
    {
    }

    /// <summary>The mess the money was given to.</summary>
    public Guid MessId { get; private set; }

    /// <summary>The month this deposit counts for.</summary>
    public Guid MonthPeriodId { get; private set; }

    /// <summary>The member who gave the money.</summary>
    public Guid MessMemberId { get; private set; }

    /// <summary>Amount in BDT.</summary>
    public decimal Amount { get; private set; }

    /// <summary>The day the money was given.</summary>
    public DateOnly Date { get; private set; }

    /// <summary>Optional note, for example "bKash" or "cash to Manager".</summary>
    public string? Note { get; private set; }

    /// <summary>The user (Manager) who recorded it.</summary>
    public Guid RecordedByUserId { get; private set; }

    /// <summary>Records a deposit inside an open month.</summary>
    public static Deposit Record(
        MonthPeriod month,
        Guid messMemberId,
        decimal amount,
        DateOnly date,
        string? note,
        Guid recordedByUserId)
    {
        ArgumentNullException.ThrowIfNull(month);
        month.EnsureOpen();

        if (!month.Contains(date))
        {
            throw new DomainException($"The date must be in {month.FirstDay:MMMM yyyy}.");
        }

        if (amount <= 0 || amount > MaxAmount)
        {
            throw new DomainException($"Deposit amount must be more than 0 and at most {MaxAmount:0}.");
        }

        return new Deposit
        {
            MessId = month.MessId,
            MonthPeriodId = month.Id,
            MessMemberId = messMemberId,
            Amount = decimal.Round(amount, 2),
            Date = date,
            Note = Guard.Optional(note, "Note", NoteMaxLength),
            RecordedByUserId = recordedByUserId
        };
    }

    /// <summary>Checks that the deposit can still be removed (its month must be open).</summary>
    public void EnsureCanBeRemoved(MonthPeriod month)
    {
        ArgumentNullException.ThrowIfNull(month);

        if (month.Id != MonthPeriodId)
        {
            throw new DomainException("The month does not match this deposit.");
        }

        month.EnsureOpen();
    }
}
