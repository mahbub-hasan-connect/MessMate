using MessMate.Application.Common;
using MessMate.Application.Common.Interfaces;
using MessMate.Application.Features.Bills;
using MessMate.Application.Features.Meals;
using MessMate.Application.Features.Settlement;
using MessMate.Domain.Common;
using MessMate.Domain.Entities;
using MessMate.Domain.Enums;

namespace MessMate.Application.Features.Dashboard;

/// <summary>
/// Builds the two dashboards. The mess overview (for everyone): the month's meal account for
/// every member, cash in hand, today's meal count and bazar spending by day, category and item.
/// Each member's own dashboard: only their personal meal account, bills and net balance.
/// Read-only.
/// </summary>
public sealed class DashboardService(
    IMessRepository messRepository,
    IMonthRepository monthRepository,
    IBazarRepository bazarRepository,
    SettlementService settlementService,
    MealService mealService,
    BillService billService,
    TimeProvider timeProvider)
{
    /// <summary>
    /// The caller's own dashboard for one month: meal account, rent and bill shares, and the
    /// net balance. Any active member may view their own; it never contains other members' numbers.
    /// </summary>
    public async Task<MyDashboardResponse> GetMineAsync(
        Guid userId,
        Guid messId,
        int year,
        int month,
        CancellationToken cancellationToken = default)
    {
        var mess = await messRepository.GetRequiredAsync(messId, cancellationToken);
        var me = MessAccess.RequireActiveMember(mess, userId);

        var settlement = await settlementService.GetAsync(userId, messId, year, month, cancellationToken);
        var myRow = settlement.Members.SingleOrDefault(m => m.MemberId == me.Id);
        var bills = await billService.GetMineAsync(userId, messId, year, month, cancellationToken);

        var mealBalance = myRow?.Balance ?? 0;
        var rent = bills.Lines.Where(l => l.Category == BillCategory.Rent).Sum(l => l.Share);

        return new MyDashboardResponse(
            mess.Name,
            year,
            month,
            settlement.Status,
            me.Role,
            settlement.MealRate,
            myRow?.Meals ?? 0,
            myRow?.MealCost ?? 0,
            myRow?.Deposit ?? 0,
            mealBalance,
            rent,
            bills.Total - rent,
            bills.Total,
            bills.Paid,
            bills.Due,
            bills.Status,
            mealBalance - bills.Due,
            await MealsTodayAsync(userId, messId, year, month, me.Id, cancellationToken));
    }

    /// <summary>
    /// The mess overview of one month (the "general dashboard"): meal rate, total meals, expense,
    /// deposits, cash, spending charts and every member's meal account. Any active member may view
    /// it; it contains only the shared meal account, never rent, bills or personal details.
    /// </summary>
    public async Task<DashboardResponse> GetAsync(
        Guid userId,
        Guid messId,
        int year,
        int month,
        CancellationToken cancellationToken = default)
    {
        var mess = await messRepository.GetRequiredAsync(messId, cancellationToken);
        MessAccess.RequireActiveMember(mess, userId);

        var settlement = await settlementService.GetAsync(userId, messId, year, month, cancellationToken);

        var period = await monthRepository.FindAsync(messId, year, month, cancellationToken);
        var approved = period is null
            ? []
            : (await bazarRepository.ListByMonthAsync(period.Id, cancellationToken))
                .Where(e => e.Status == BazarStatus.Approved)
                .ToList();

        return new DashboardResponse(
            mess.Name,
            year,
            month,
            settlement.Status,
            settlement.MealRate,
            settlement.TotalBazar,
            settlement.PendingBazarCount,
            settlement.TotalMeals,
            settlement.TotalDeposits,
            settlement.CashInHand,
            await MealsTodayAsync(userId, messId, year, month, onlyMemberId: null, cancellationToken),
            ByCategory(approved),
            ByItem(approved),
            approved
                .GroupBy(e => e.Date)
                .OrderBy(g => g.Key)
                .Select(g => new DailySpend(g.Key, g.Sum(e => e.Total)))
                .ToList(),
            settlement.Members);
    }

    /// <summary>Today's meals for everyone (the cook's count), or for one member only.</summary>
    private async Task<decimal?> MealsTodayAsync(
        Guid userId,
        Guid messId,
        int year,
        int month,
        Guid? onlyMemberId,
        CancellationToken cancellationToken)
    {
        var today = LocalTime.Today(timeProvider);
        if (today.Year != year || today.Month != month)
        {
            return null;
        }

        var board = await mealService.GetBoardAsync(userId, messId, year, month, cancellationToken);
        var days = board.Members
            .Where(m => onlyMemberId is null || m.MemberId == onlyMemberId)
            .SelectMany(m => m.Days)
            .Where(d => d.Date == today)
            .ToList();

        return onlyMemberId is not null && days.Count == 0 ? null : days.Sum(d => d.Count);
    }

    /// <summary>Most items shown by name on the item chart; the rest are added up as "Others".</summary>
    public const int TopItems = 8;

    /// <summary>
    /// Spending per item. Lines are grouped by <see cref="ItemNames.Key"/>, so "Rice" and "rice"
    /// are one slice; the slice is labelled with the newest spelling.
    /// </summary>
    public static List<ItemSpend> ByItem(IEnumerable<BazarEntry> entries)
    {
        var items = entries
            .OrderByDescending(e => e.Date)
            .SelectMany(e => e.Lines)
            .GroupBy(l => ItemNames.Key(l.ItemName))
            .Select(g => new ItemSpend(g.First().ItemName, g.Sum(l => l.LineTotal)))
            .OrderByDescending(i => i.Amount)
            .ToList();

        if (items.Count <= TopItems)
        {
            return items;
        }

        var top = items.Take(TopItems - 1).ToList();
        top.Add(new ItemSpend("Others", items.Skip(TopItems - 1).Sum(i => i.Amount)));
        return top;
    }

    // Category totals come from bazar lines, because one bazar trip usually mixes categories.
    private static List<CategorySpend> ByCategory(IEnumerable<BazarEntry> entries) =>
        entries
            .SelectMany(e => e.Lines)
            .GroupBy(l => l.Category)
            .Select(g => new CategorySpend(g.Key, g.Sum(l => l.LineTotal)))
            .OrderByDescending(c => c.Amount)
            .ToList();
}
