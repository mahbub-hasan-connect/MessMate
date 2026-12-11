using MessMate.Domain.Common;
using MessMate.Domain.Enums;

namespace MessMate.Domain.Entities;

/// <summary>
/// One shopping trip: who bought, on which day, the itemised lines and the total (FR-BAZ-03/04).
/// Only <see cref="BazarStatus.Approved"/> entries count in the month's meal rate (FR-BAZ-08).
/// </summary>
public sealed class BazarEntry : BaseEntity
{
    /// <summary>Most lines one entry can have.</summary>
    public const int MaxLines = 100;

    /// <summary>Maximum length of the buyer's note and the Manager's decision note.</summary>
    public const int NoteMaxLength = 500;

    private readonly List<BazarLine> _lines = [];

    // Required by EF Core to rebuild the object from the database.
    private BazarEntry()
    {
    }

    /// <summary>The mess.</summary>
    public Guid MessId { get; private set; }

    /// <summary>The month the purchase belongs to.</summary>
    public Guid MonthPeriodId { get; private set; }

    /// <summary>The member who bought the items (and paid, until deposits are settled).</summary>
    public Guid BuyerMemberId { get; private set; }

    /// <summary>The purchase day (local date).</summary>
    public DateOnly Date { get; private set; }

    /// <summary>Optional note, e.g. "Bought for the guest dinner".</summary>
    public string? Note { get; private set; }

    /// <summary>Pending, Approved or Rejected.</summary>
    public BazarStatus Status { get; private set; }

    /// <summary>The Manager who approved or rejected it.</summary>
    public Guid? DecidedByUserId { get; private set; }

    /// <summary>The Manager's reason when rejecting.</summary>
    public string? DecisionNote { get; private set; }

    /// <summary>Sum of all line totals, kept up to date whenever lines change.</summary>
    public decimal Total { get; private set; }

    /// <summary>The itemised lines.</summary>
    public IReadOnlyCollection<BazarLine> Lines => _lines.AsReadOnly();

    /// <summary>Records a new bazar entry in an open month. It starts as Pending.</summary>
    public static BazarEntry Create(
        MonthPeriod month,
        Guid buyerMemberId,
        DateOnly date,
        string? note,
        IReadOnlyCollection<BazarLineDraft> lines)
    {
        ArgumentNullException.ThrowIfNull(month);

        var entry = new BazarEntry
        {
            MessId = month.MessId,
            MonthPeriodId = month.Id,
            BuyerMemberId = buyerMemberId,
            Status = BazarStatus.Pending
        };

        entry.Replace(month, date, note, lines);
        return entry;
    }

    /// <summary>
    /// Replaces the date, note and all lines. The new date must stay in the same (open) month;
    /// to move a purchase to another month, delete it and enter it again.
    /// </summary>
    public void Replace(MonthPeriod month, DateOnly date, string? note, IReadOnlyCollection<BazarLineDraft> lines)
    {
        ArgumentNullException.ThrowIfNull(month);
        ArgumentNullException.ThrowIfNull(lines);

        if (month.Id != MonthPeriodId)
        {
            throw new DomainException("A bazar entry cannot be moved to another month.");
        }

        month.EnsureOpen();

        // FR-SYS-05: the date must fall inside the entry's month.
        if (!month.Contains(date))
        {
            throw new DomainException($"The date must be in {month.FirstDay:MMMM yyyy}.");
        }

        if (lines.Count is 0 or > MaxLines)
        {
            throw new DomainException($"A bazar entry needs between 1 and {MaxLines} lines.");
        }

        // Build every line first: if one is invalid, nothing about the entry changes.
        var newLines = lines.Select(draft => BazarLine.Create(Id, draft)).ToList();
        var validNote = Guard.Optional(note, "Note", NoteMaxLength);

        Date = date;
        Note = validNote;
        _lines.Clear();
        _lines.AddRange(newLines);
        Total = newLines.Sum(l => l.LineTotal);
    }

    /// <summary>The Manager approves a pending entry; it now counts in the meal rate.</summary>
    public void Approve(MonthPeriod month, Guid managerUserId)
    {
        EnsureMonth(month);
        EnsureStatus(BazarStatus.Pending, "Only a pending bazar entry can be approved.");

        Status = BazarStatus.Approved;
        DecidedByUserId = managerUserId;
        DecisionNote = null;
    }

    /// <summary>The Manager rejects a pending entry. A reason is required.</summary>
    public void Reject(MonthPeriod month, Guid managerUserId, string reason)
    {
        EnsureMonth(month);
        EnsureStatus(BazarStatus.Pending, "Only a pending bazar entry can be rejected.");

        var validReason = Guard.Required(reason, "Rejection reason", NoteMaxLength);

        Status = BazarStatus.Rejected;
        DecidedByUserId = managerUserId;
        DecisionNote = validReason;
    }

    /// <summary>Sends the entry back for approval (after a member edits it).</summary>
    public void ResubmitForApproval()
    {
        Status = BazarStatus.Pending;
        DecidedByUserId = null;
        DecisionNote = null;
    }

    /// <summary>Throws unless the entry's month is the given one and still open (used before deleting).</summary>
    public void EnsureMonth(MonthPeriod month)
    {
        ArgumentNullException.ThrowIfNull(month);

        if (month.Id != MonthPeriodId)
        {
            throw new DomainException("The month does not match this bazar entry.");
        }

        month.EnsureOpen();
    }

    private void EnsureStatus(BazarStatus expected, string message)
    {
        if (Status != expected)
        {
            throw new DomainException(message);
        }
    }
}
