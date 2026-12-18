using MessMate.Domain.Common;
using MessMate.Domain.Enums;

namespace MessMate.Domain.Entities;

/// <summary>
/// A shared bill of the mess for one month (flat rent, electricity, gas, cook, ...). By default it
/// is split equally among the members who lived in the mess that month; the Manager can give some
/// members a fixed (custom) share and the others split the rest (see <see cref="Services.BillSplitter"/>).
/// Bills are kept separate from the meal account.
/// </summary>
public sealed class Bill : BaseEntity
{
    /// <summary>Maximum length of the note.</summary>
    public const int NoteMaxLength = 200;

    /// <summary>Longest name of a custom bill, e.g. "Cleaning" or "Security guard".</summary>
    public const int CustomNameMaxLength = 40;

    /// <summary>Largest single bill accepted, to catch typing mistakes (an extra zero).</summary>
    public const decimal MaxAmount = 1_000_000m;

    private readonly List<BillShare> _fixedShares = [];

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

    /// <summary>The name of a <see cref="BillCategory.Custom"/> bill, e.g. "Cleaning"; <c>null</c> for the other kinds.</summary>
    public string? CustomName { get; private set; }

    /// <summary>Optional note, for example "DESCO meter 2".</summary>
    public string? Note { get; private set; }

    /// <summary>The user (Manager) who recorded it.</summary>
    public Guid RecordedByUserId { get; private set; }

    /// <summary>Members with a custom amount; empty when the bill is split equally.</summary>
    public IReadOnlyCollection<BillShare> FixedShares => _fixedShares.AsReadOnly();

    /// <summary>True when at least one member has a custom amount.</summary>
    public bool IsCustomSplit => _fixedShares.Count > 0;

    /// <summary>Member id → custom amount, as <see cref="Services.BillSplitter.Split"/> takes it.</summary>
    public IReadOnlyDictionary<Guid, decimal> FixedShareAmounts => _fixedShares.ToDictionary(s => s.MessMemberId, s => s.Amount);

    /// <summary>Records a bill inside an open month.</summary>
    /// <param name="month">The bill's month (must be open).</param>
    /// <param name="category">What kind of bill.</param>
    /// <param name="amount">The whole mess's total.</param>
    /// <param name="date">A day inside the month.</param>
    /// <param name="note">Optional note.</param>
    /// <param name="recordedByUserId">The Manager.</param>
    /// <param name="fixedShares">Custom amounts for some members (empty: split equally). They cannot add up to more than the bill.</param>
    /// <param name="customName">The bill's own name; required for a <see cref="BillCategory.Custom"/> bill, ignored for the others.</param>
    public static Bill Record(
        MonthPeriod month,
        BillCategory category,
        decimal amount,
        DateOnly date,
        string? note,
        Guid recordedByUserId,
        IReadOnlyCollection<BillShareDraft>? fixedShares = null,
        string? customName = null)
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

        var bill = new Bill
        {
            MessId = month.MessId,
            MonthPeriodId = month.Id,
            Category = category,
            CustomName = category == BillCategory.Custom ? CleanName(customName) : null,
            Amount = decimal.Round(amount, 2),
            Date = date,
            Note = Guard.Optional(note, "Note", NoteMaxLength),
            RecordedByUserId = recordedByUserId
        };

        var shares = fixedShares ?? [];
        if (shares.Select(s => s.MemberId).Distinct().Count() != shares.Count)
        {
            throw new DomainException("Each member can have only one custom share of a bill.");
        }

        bill._fixedShares.AddRange(shares.Select(s => BillShare.Create(bill.Id, s)));

        if (bill._fixedShares.Sum(s => s.Amount) > bill.Amount)
        {
            throw new DomainException($"The custom shares add up to more than the bill (৳{bill.Amount:0.00}).");
        }

        return bill;
    }

    /// <summary>
    /// Trims a custom bill's name and squeezes inner spaces, so "  cleaning   bill " becomes "cleaning bill".
    /// </summary>
    private static string CleanName(string? name)
    {
        var clean = string.Join(' ', (name ?? string.Empty).Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries));
        return Guard.Required(clean, "Bill name", CustomNameMaxLength);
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
