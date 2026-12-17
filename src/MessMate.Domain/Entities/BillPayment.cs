using MessMate.Domain.Common;

namespace MessMate.Domain.Entities;

/// <summary>
/// Money a member paid towards their rent and bills of one month, recorded by the Manager.
/// A member's bills are Paid when their payments cover their shares.
/// </summary>
public sealed class BillPayment : BaseEntity
{
    /// <summary>Maximum length of the note.</summary>
    public const int NoteMaxLength = 200;

    // Required by EF Core to rebuild the object from the database.
    private BillPayment()
    {
    }

    /// <summary>The mess.</summary>
    public Guid MessId { get; private set; }

    /// <summary>The month whose bills this pays (not necessarily the month it was paid in).</summary>
    public Guid MonthPeriodId { get; private set; }

    /// <summary>The member who paid.</summary>
    public Guid MessMemberId { get; private set; }

    /// <summary>Amount in BDT.</summary>
    public decimal Amount { get; private set; }

    /// <summary>The day the money was received.</summary>
    public DateOnly Date { get; private set; }

    /// <summary>Optional note, e.g. "bKash".</summary>
    public string? Note { get; private set; }

    /// <summary>The Manager who recorded it.</summary>
    public Guid RecordedByUserId { get; private set; }

    /// <summary>
    /// Records a payment for a month's bills. Allowed after the month is closed too, because rent
    /// is usually paid in the first days of the next month.
    /// </summary>
    public static BillPayment Record(MonthPeriod month, Guid messMemberId, decimal amount, DateOnly date, string? note, Guid recordedByUserId)
    {
        ArgumentNullException.ThrowIfNull(month);

        if (amount <= 0 || amount > Bill.MaxAmount)
        {
            throw new DomainException($"Payment must be more than 0 and at most {Bill.MaxAmount:0}.");
        }

        return new BillPayment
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
}
