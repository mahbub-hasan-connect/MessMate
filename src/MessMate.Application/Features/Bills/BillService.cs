using MessMate.Application.Common;
using MessMate.Application.Common.Exceptions;
using MessMate.Application.Common.Interfaces;
using MessMate.Application.Features.Meals;
using MessMate.Domain.Common;
using MessMate.Domain.Entities;
using MessMate.Domain.Enums;
using MessMate.Domain.Services;

namespace MessMate.Application.Features.Bills;

/// <summary>
/// Shared bills (flat rent, electricity, gas, cook, ...), how they are split, and who has paid.
/// Kept apart from the meal account.
/// </summary>
/// <remarks>
/// <list type="bullet">
/// <item>Only the Manager records, removes or copies bills, records payments, and sees the whole mess's
/// bills and every member's shares. Rent and bills are private (FR-PRIV-01).</item>
/// <item>A member sees only their own shares, payments and status ("my bills").</item>
/// <item>A bill is split among the members who lived in the mess that month (the meal board's
/// members): custom amounts first, the rest equally (<see cref="BillSplitter.Split"/>).</item>
/// </list>
/// </remarks>
public sealed class BillService(
    IMessRepository messRepository,
    IMonthRepository monthRepository,
    IBillRepository billRepository,
    MealService mealService,
    IAuditLogRepository auditLog,
    IMemberProfileRepository profileRepository,
    TimeProvider timeProvider)
{
    private DateTime NowUtc => timeProvider.GetUtcNow().UtcDateTime;

    /// <summary>Records a shared bill for the month of its date, split equally or with custom amounts (Manager only).</summary>
    public async Task<BillResponse> RecordAsync(
        Guid userId,
        Guid messId,
        RecordBillRequest request,
        CancellationToken cancellationToken = default)
    {
        var mess = await messRepository.GetRequiredAsync(messId, cancellationToken);
        MessAccess.RequireManager(mess, userId);

        var residents = await ResidentsAsync(mess, userId, request.Date.Year, request.Date.Month, cancellationToken);
        var month = await monthRepository.GetOrOpenAsync(messId, request.Date.Year, request.Date.Month, cancellationToken);
        var bill = Bill.Record(
            month,
            request.Category,
            request.Amount,
            request.Date,
            request.Note,
            userId,
            (request.FixedShares ?? []).Select(s => new BillShareDraft(s.MemberId, s.Amount)).ToList(),
            request.CustomName);

        EnsureSplittable(bill, residents);
        billRepository.Add(bill);
        Audit(bill.MessId, userId, nameof(Bill), bill.Id, "BillRecorded", null, Describe(bill));

        await billRepository.SaveChangesAsync(cancellationToken);
        return (await ToResponsesAsync(mess, [bill], cancellationToken))[0];
    }

    /// <summary>Removes a wrongly entered bill while its month is still open (Manager only).</summary>
    public async Task DeleteAsync(Guid userId, Guid messId, Guid billId, CancellationToken cancellationToken = default)
    {
        var mess = await messRepository.GetRequiredAsync(messId, cancellationToken);
        MessAccess.RequireManager(mess, userId);

        var bill = await billRepository.FindByIdAsync(billId, cancellationToken);
        if (bill is null || bill.MessId != messId)
        {
            throw new NotFoundException("Bill not found.");
        }

        var month = await monthRepository.FindByIdAsync(bill.MonthPeriodId, cancellationToken)
            ?? throw new InvalidOperationException("A bill's month is missing.");
        bill.EnsureCanBeRemoved(month);

        Audit(bill.MessId, userId, nameof(Bill), bill.Id, "BillDeleted", Describe(bill), null);

        billRepository.Remove(bill);
        await billRepository.SaveChangesAsync(cancellationToken);
    }

    /// <summary>
    /// Copies last month's bills (amounts, notes and custom shares of members still living here)
    /// into an empty month, dated its first day — handy for fixed bills like rent (Manager only).
    /// </summary>
    /// <returns>The new bills.</returns>
    public async Task<IReadOnlyList<BillResponse>> CopyPreviousMonthAsync(
        Guid userId,
        Guid messId,
        CopyBillsRequest request,
        CancellationToken cancellationToken = default)
    {
        EnsureValidMonth(request.Year, request.Month);

        var mess = await messRepository.GetRequiredAsync(messId, cancellationToken);
        MessAccess.RequireManager(mess, userId);

        if ((await ListBillsAsync(messId, request.Year, request.Month, cancellationToken)).Count > 0)
        {
            throw new DomainException("This month already has bills. Copying works only into an empty month.");
        }

        var firstDay = new DateOnly(request.Year, request.Month, 1);
        var previous = firstDay.AddMonths(-1);
        var source = await ListBillsAsync(messId, previous.Year, previous.Month, cancellationToken);
        if (source.Count == 0)
        {
            throw new DomainException($"There are no bills in {previous:MMMM yyyy} to copy.");
        }

        var residents = await ResidentsAsync(mess, userId, request.Year, request.Month, cancellationToken);
        var month = await monthRepository.GetOrOpenAsync(messId, request.Year, request.Month, cancellationToken);

        var copies = source
            .OrderBy(b => b.Date)
            .ThenBy(b => b.CreatedAtUtc)
            .Select(b =>
            {
                var shares = b.FixedShares
                    .Where(s => residents.Contains(s.MessMemberId))
                    .Select(s => new BillShareDraft(s.MessMemberId, s.Amount))
                    .ToList();
                var copy = Bill.Record(month, b.Category, b.Amount, firstDay, b.Note, userId, shares, b.CustomName);
                EnsureSplittable(copy, residents);
                return copy;
            })
            .ToList();

        foreach (var bill in copies)
        {
            billRepository.Add(bill);
            Audit(bill.MessId, userId, nameof(Bill), bill.Id, "BillRecorded", null, $"{Describe(bill)} (copied from {previous:MMMM yyyy})");
        }

        await billRepository.SaveChangesAsync(cancellationToken);
        return await ToResponsesAsync(mess, copies, cancellationToken);
    }

    /// <summary>
    /// A month's bills: the total per kind of bill (the "totals board") and every bill with its
    /// split. Manager only, because rent and bills are private.
    /// </summary>
    public async Task<BillMonthResponse> ListMonthAsync(
        Guid userId,
        Guid messId,
        int year,
        int month,
        CancellationToken cancellationToken = default)
    {
        EnsureValidMonth(year, month);

        var mess = await messRepository.GetRequiredAsync(messId, cancellationToken);
        MessAccess.RequireManager(mess, userId);

        var bills = await ListBillsAsync(messId, year, month, cancellationToken);
        var account = await BuildAccountAsync(mess, userId, year, month, cancellationToken);

        return new BillMonthResponse(
            year,
            month,
            bills.Sum(b => b.Amount),
            bills
                .GroupBy(KindOf)
                .OrderBy(g => SortOrder(g.Key.Category)).ThenBy(g => g.Key.Name)
                .Select(g => new CategoryTotal(g.Key.Category, g.Sum(b => b.Amount), g.First().CustomName))
                .ToList(),
            await ToResponsesAsync(
                mess,
                bills.OrderByDescending(b => b.Date).ThenByDescending(b => b.CreatedAtUtc).ToList(),
                cancellationToken),
            account.Payments);
    }

    /// <summary>
    /// Every resident's share of each kind of bill, what they paid and what they still owe
    /// (Manager only).
    /// </summary>
    public async Task<IReadOnlyList<MemberBillsRow>> GetMembersAsync(
        Guid userId,
        Guid messId,
        int year,
        int month,
        CancellationToken cancellationToken = default)
    {
        EnsureValidMonth(year, month);

        var mess = await messRepository.GetRequiredAsync(messId, cancellationToken);
        MessAccess.RequireManager(mess, userId);

        var account = await BuildAccountAsync(mess, userId, year, month, cancellationToken);
        return account.Rows;
    }

    /// <summary>The caller's own shares, payments and status for a month. Shows nothing about other members.</summary>
    public async Task<MyBillsResponse> GetMineAsync(
        Guid userId,
        Guid messId,
        int year,
        int month,
        CancellationToken cancellationToken = default)
    {
        EnsureValidMonth(year, month);

        var mess = await messRepository.GetRequiredAsync(messId, cancellationToken);
        var me = MessAccess.RequireActiveMember(mess, userId);

        var account = await BuildAccountAsync(mess, userId, year, month, cancellationToken);
        var row = account.Rows.SingleOrDefault(r => r.MemberId == me.Id);

        return new MyBillsResponse(
            year,
            month,
            row?.Shares ?? [],
            row?.Total ?? 0,
            row?.Paid ?? 0,
            row?.Due ?? 0,
            row?.Status ?? BillPaymentStatus.NoBills,
            account.Payments.Where(p => p.MemberId == me.Id).ToList());
    }

    /// <summary>
    /// Records money a member paid towards a month's rent and bills (Manager only). Without an
    /// amount, records everything they still owe for that month ("mark as paid").
    /// </summary>
    public async Task<BillPaymentResponse> RecordPaymentAsync(
        Guid userId,
        Guid messId,
        RecordBillPaymentRequest request,
        CancellationToken cancellationToken = default)
    {
        EnsureValidMonth(request.Year, request.Month);

        var mess = await messRepository.GetRequiredAsync(messId, cancellationToken);
        MessAccess.RequireManager(mess, userId);
        var member = mess.GetMember(request.MemberId);

        if (request.Date > LocalTime.Today(timeProvider))
        {
            throw new DomainException("A payment date cannot be in the future.");
        }

        var amount = request.Amount;
        if (amount is null)
        {
            var account = await BuildAccountAsync(mess, userId, request.Year, request.Month, cancellationToken);
            amount = account.Rows.SingleOrDefault(r => r.MemberId == member.Id)?.Due ?? 0;
            if (amount <= 0)
            {
                throw new DomainException("This member owes nothing for that month.");
            }
        }

        var month = await monthRepository.GetOrOpenAsync(messId, request.Year, request.Month, cancellationToken);
        var payment = BillPayment.Record(month, member.Id, amount.Value, request.Date, request.Note, userId);
        billRepository.AddPayment(payment);

        var name = (await profileRepository.GetNamesAsync([member.UserId], cancellationToken))[member.UserId];
        Audit(messId, userId, nameof(BillPayment), payment.Id, "BillPaymentRecorded", null,
            $"{name}, bills of {month.FirstDay:MMMM yyyy}: ৳{payment.Amount:0.00} on {payment.Date:yyyy-MM-dd}");

        await billRepository.SaveChangesAsync(cancellationToken);
        return new BillPaymentResponse(payment.Id, member.Id, name, payment.Amount, payment.Date, payment.Note);
    }

    /// <summary>Removes a wrongly recorded payment (Manager only).</summary>
    public async Task DeletePaymentAsync(Guid userId, Guid messId, Guid paymentId, CancellationToken cancellationToken = default)
    {
        var mess = await messRepository.GetRequiredAsync(messId, cancellationToken);
        MessAccess.RequireManager(mess, userId);

        var payment = await billRepository.FindPaymentByIdAsync(paymentId, cancellationToken);
        if (payment is null || payment.MessId != messId)
        {
            throw new NotFoundException("Payment not found.");
        }

        Audit(messId, userId, nameof(BillPayment), payment.Id, "BillPaymentDeleted", $"৳{payment.Amount:0.00} on {payment.Date:yyyy-MM-dd}", null);
        billRepository.RemovePayment(payment);
        await billRepository.SaveChangesAsync(cancellationToken);
    }

    // ---------------------------------------------------------------- Helpers

    private sealed record MonthAccount(IReadOnlyList<MemberBillsRow> Rows, IReadOnlyList<BillPaymentResponse> Payments);

    /// <summary>Every resident's shares, payments and status for a month.</summary>
    private async Task<MonthAccount> BuildAccountAsync(Mess mess, Guid userId, int year, int month, CancellationToken cancellationToken)
    {
        // The board lists exactly the members who lived here that month (Manager first).
        var board = await mealService.GetBoardAsync(userId, mess.Id, year, month, cancellationToken);
        var residentIds = board.Members.Select(m => m.MemberId).ToList();

        var period = await monthRepository.FindAsync(mess.Id, year, month, cancellationToken);
        var bills = period is null ? [] : await billRepository.ListByMonthAsync(period.Id, cancellationToken);
        var payments = period is null ? [] : await billRepository.ListPaymentsByMonthAsync(period.Id, cancellationToken);

        // Members who paid or have a custom share but are not on the board (rare: left early) still get a row.
        var memberIds = residentIds
            .Concat(bills.SelectMany(b => b.FixedShares.Select(s => s.MessMemberId)))
            .Concat(payments.Select(p => p.MessMemberId))
            .Distinct()
            .ToList();
        var names = await NamesAsync(mess, memberIds, cancellationToken);

        var shares = memberIds.ToDictionary(id => id, _ => new Dictionary<BillKind, (decimal Share, bool IsCustom, string? Name)>());
        foreach (var bill in bills)
        {
            foreach (var (memberId, share) in BillSplitter.Split(bill.Amount, residentIds, bill.FixedShareAmounts))
            {
                var byCategory = shares[memberId];
                var kind = KindOf(bill);
                var (current, isCustom, name) = byCategory.GetValueOrDefault(kind);
                byCategory[kind] = (current + share, isCustom || bill.FixedShareAmounts.ContainsKey(memberId), name ?? bill.CustomName);
            }
        }

        var rows = memberIds
            .Select(id =>
            {
                var lines = shares[id]
                    .OrderBy(kv => SortOrder(kv.Key.Category)).ThenBy(kv => kv.Key.Name)
                    .Select(kv => new MemberBillShare(kv.Key.Category, kv.Value.Share, kv.Value.IsCustom, kv.Value.Name))
                    .ToList();
                var total = lines.Sum(l => l.Share);
                var paid = payments.Where(p => p.MessMemberId == id).Sum(p => p.Amount);
                var due = Math.Max(0, total - paid);
                return new MemberBillsRow(id, names[id], lines, total, paid, due, StatusOf(total, paid));
            })
            .ToList();

        var paymentResponses = payments
            .OrderBy(p => p.Date)
            .Select(p => new BillPaymentResponse(p.Id, p.MessMemberId, names[p.MessMemberId], p.Amount, p.Date, p.Note))
            .ToList();

        return new MonthAccount(rows, paymentResponses);
    }

    internal static BillPaymentStatus StatusOf(decimal total, decimal paid) =>
        total <= 0 ? (paid > 0 ? BillPaymentStatus.Paid : BillPaymentStatus.NoBills)
        : paid >= total ? BillPaymentStatus.Paid
        : paid > 0 ? BillPaymentStatus.PartlyPaid
        : BillPaymentStatus.Due;

    /// <summary>The ids of the members who lived in the mess that month.</summary>
    private async Task<HashSet<Guid>> ResidentsAsync(Mess mess, Guid userId, int year, int month, CancellationToken cancellationToken) =>
        (await mealService.GetBoardAsync(userId, mess.Id, year, month, cancellationToken)).Members.Select(m => m.MemberId).ToHashSet();

    /// <summary>Custom amounts must be for residents of that month, and the bill must split without a gap.</summary>
    private static void EnsureSplittable(Bill bill, HashSet<Guid> residents)
    {
        if (bill.FixedShares.Any(s => !residents.Contains(s.MessMemberId)))
        {
            throw new DomainException("A custom share is for someone who did not live in the mess that month.");
        }

        BillSplitter.Split(bill.Amount, residents, bill.FixedShareAmounts);
    }

    private async Task<IReadOnlyList<BillResponse>> ToResponsesAsync(Mess mess, IReadOnlyList<Bill> bills, CancellationToken cancellationToken)
    {
        var names = await NamesAsync(mess, bills.SelectMany(b => b.FixedShares.Select(s => s.MessMemberId)), cancellationToken);
        return bills
            .Select(b => new BillResponse(
                b.Id,
                b.Category,
                b.Amount,
                b.Date,
                b.Note,
                b.IsCustomSplit,
                b.FixedShares.Select(s => new BillShareResponse(s.MessMemberId, names[s.MessMemberId], s.Amount)).ToList(),
                b.CustomName))
            .ToList();
    }

    private async Task<Dictionary<Guid, string>> NamesAsync(Mess mess, IEnumerable<Guid> memberIds, CancellationToken cancellationToken)
    {
        var ids = memberIds.Distinct().ToList();
        var userIds = ids.ToDictionary(id => id, id => mess.GetMember(id).UserId);
        var names = await profileRepository.GetNamesAsync(userIds.Values, cancellationToken);
        return ids.ToDictionary(id => id, id => names[userIds[id]]);
    }

    private async Task<IReadOnlyList<Bill>> ListBillsAsync(Guid messId, int year, int month, CancellationToken cancellationToken)
    {
        var period = await monthRepository.FindAsync(messId, year, month, cancellationToken);
        return period is null ? [] : await billRepository.ListByMonthAsync(period.Id, cancellationToken);
    }

    /// <summary>
    /// One kind of bill on the boards: the category, plus the name for a Custom bill, so "Cleaning" and
    /// "Security" get their own columns. Names match ignoring case ("cleaning" joins "Cleaning").
    /// </summary>
    private readonly record struct BillKind(BillCategory Category, string? Name);

    private static BillKind KindOf(Bill bill) => new(bill.Category, bill.CustomName?.ToUpperInvariant());

    /// <summary>Flat rent first, then the other bills in their usual order (custom bills last).</summary>
    private static int SortOrder(BillCategory category) => category == BillCategory.Rent ? -1 : (int)category;

    private static void EnsureValidMonth(int year, int month)
    {
        if (year is < 2000 or > 2100 || month is < 1 or > 12)
        {
            throw new DomainException("Invalid month.");
        }
    }

    private void Audit(Guid messId, Guid userId, string entity, Guid entityId, string action, string? before, string? after) =>
        auditLog.Add(AuditLog.Record(messId, userId, entity, entityId, action, before, after, NowUtc));

    private static string Describe(Bill bill) =>
        $"{bill.CustomName ?? bill.Category.ToString()}, {bill.Date:yyyy-MM-dd}: ৳{bill.Amount:0.00}" +
        (bill.IsCustomSplit ? $" ({bill.FixedShares.Count} custom shares)" : " (equal split)");
}
