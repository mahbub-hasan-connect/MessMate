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
/// Shared bills (electricity, gas, cook, Eid bonus, ...) and each member's "my bills" view:
/// room rent plus an equal share of every bill. Kept apart from the meal account.
/// </summary>
/// <remarks>
/// Only the Manager records or removes bills; every active member can see them. Bills are
/// split among the members who lived in the mess that month, the same people the meal board
/// lists (<see cref="MealService.GetBoardAsync"/>).
/// </remarks>
public sealed class BillService(
    IMessRepository messRepository,
    IMonthRepository monthRepository,
    IBillRepository billRepository,
    MealService mealService,
    IAuditLogRepository auditLog,
    TimeProvider timeProvider)
{
    private DateTime NowUtc => timeProvider.GetUtcNow().UtcDateTime;

    /// <summary>Records a shared bill for the month of its date (Manager only).</summary>
    public async Task<BillResponse> RecordAsync(
        Guid userId,
        Guid messId,
        RecordBillRequest request,
        CancellationToken cancellationToken = default)
    {
        var mess = await messRepository.GetRequiredAsync(messId, cancellationToken);
        MessAccess.RequireManager(mess, userId);

        var month = await monthRepository.GetOrOpenAsync(messId, request.Date.Year, request.Date.Month, cancellationToken);
        var bill = Bill.Record(month, request.Category, request.Amount, request.Date, request.Note, userId);
        billRepository.Add(bill);

        Audit(bill, userId, "BillRecorded", null, Describe(bill));

        await billRepository.SaveChangesAsync(cancellationToken);
        return BillResponse.From(bill);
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

        Audit(bill, userId, "BillDeleted", Describe(bill), null);

        billRepository.Remove(bill);
        await billRepository.SaveChangesAsync(cancellationToken);
    }

    /// <summary>All shared bills of a month. Any active member may view them.</summary>
    public async Task<BillMonthResponse> ListMonthAsync(
        Guid userId,
        Guid messId,
        int year,
        int month,
        CancellationToken cancellationToken = default)
    {
        EnsureValidMonth(year, month);

        var mess = await messRepository.GetRequiredAsync(messId, cancellationToken);
        MessAccess.RequireActiveMember(mess, userId);

        var bills = await ListBillsAsync(messId, year, month, cancellationToken);

        return new BillMonthResponse(
            year,
            month,
            bills.Sum(b => b.Amount),
            bills
                .OrderByDescending(b => b.Date)
                .ThenByDescending(b => b.CreatedAtUtc)
                .Select(BillResponse.From)
                .ToList());
    }

    /// <summary>
    /// The caller's own non-meal costs for a month: room rent (in full, if they lived here
    /// that month) and their equal share of each bill category.
    /// </summary>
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

        var split = await SplitAsync(mess, userId, year, month, cancellationToken);
        var lines = split.Categories
            .Select(c => new MyBillLine(c.Category, c.Total, c.Shares.GetValueOrDefault(me.Id)))
            .ToList();

        var rent = split.Residents.Any(r => r.MemberId == me.Id) ? me.MonthlyRent : 0m;
        return new MyBillsResponse(year, month, split.Residents.Count, rent, lines, rent + lines.Sum(l => l.MyShare));
    }

    /// <summary>
    /// Every resident's rent and bill shares for a month, so the Manager can see who owes
    /// what outside the meal account (Manager only).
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

        var split = await SplitAsync(mess, userId, year, month, cancellationToken);
        return split.Residents
            .Select(r =>
            {
                var rent = mess.GetMember(r.MemberId).MonthlyRent;
                var shares = split.Categories
                    .Select(c => new MemberBillShare(c.Category, c.Shares.GetValueOrDefault(r.MemberId)))
                    .ToList();
                return new MemberBillsRow(r.MemberId, r.FullName, rent, shares, rent + shares.Sum(s => s.Share));
            })
            .ToList();
    }

    /// <summary>
    /// The month's residents (the meal board's members, Manager first) and, per bill category,
    /// the total and each resident's equal share.
    /// </summary>
    private async Task<MonthSplit> SplitAsync(Mess mess, Guid userId, int year, int month, CancellationToken cancellationToken)
    {
        // The board lists exactly the members who lived here that month.
        var board = await mealService.GetBoardAsync(userId, mess.Id, year, month, cancellationToken);
        var residents = board.Members.Select(m => (m.MemberId, m.FullName)).ToList();
        var residentIds = residents.Select(r => r.MemberId).ToList();

        var bills = await ListBillsAsync(mess.Id, year, month, cancellationToken);
        var categories = bills
            .GroupBy(b => b.Category)
            .OrderBy(g => g.Key)
            .Select(g =>
            {
                var total = g.Sum(b => b.Amount);
                return new CategorySplit(g.Key, total, BillSplitter.SplitEqually(total, residentIds));
            })
            .ToList();

        return new MonthSplit(residents, categories);
    }

    private sealed record CategorySplit(BillCategory Category, decimal Total, IReadOnlyDictionary<Guid, decimal> Shares);

    private sealed record MonthSplit(IReadOnlyList<(Guid MemberId, string FullName)> Residents, IReadOnlyList<CategorySplit> Categories);

    private async Task<IReadOnlyList<Bill>> ListBillsAsync(Guid messId, int year, int month, CancellationToken cancellationToken)
    {
        var period = await monthRepository.FindAsync(messId, year, month, cancellationToken);
        return period is null ? [] : await billRepository.ListByMonthAsync(period.Id, cancellationToken);
    }

    private static void EnsureValidMonth(int year, int month)
    {
        if (year is < 2000 or > 2100 || month is < 1 or > 12)
        {
            throw new DomainException("Invalid month.");
        }
    }

    private void Audit(Bill bill, Guid userId, string action, string? before, string? after) =>
        auditLog.Add(AuditLog.Record(bill.MessId, userId, nameof(Bill), bill.Id, action, before, after, NowUtc));

    private static string Describe(Bill bill) => $"{bill.Category}, {bill.Date:yyyy-MM-dd}: ৳{bill.Amount:0.00}";
}
