using MessMate.Application.Common;
using MessMate.Application.Common.Interfaces;
using MessMate.Application.Features.Meals;
using MessMate.Application.Features.Settlement;
using MessMate.Domain.Entities;
using MessMate.Domain.Enums;

namespace MessMate.Application.Features.Dashboard;

/// <summary>
/// Builds the dashboard: the month's settlement plus the signed-in member's own numbers,
/// today's meal count and bazar spending by category and by day. Read-only.
/// </summary>
public sealed class DashboardService(
    IMessRepository messRepository,
    IMonthRepository monthRepository,
    IBazarRepository bazarRepository,
    SettlementService settlementService,
    MealService mealService,
    TimeProvider timeProvider)
{
    /// <summary>The dashboard for one month. Any active member may view it.</summary>
    public async Task<DashboardResponse> GetAsync(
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
            await MealsTodayAsync(userId, messId, year, month, cancellationToken),
            new MyMonthSummary(
                me.Id,
                me.Role,
                myRow?.Meals ?? 0,
                myRow?.MealCost ?? 0,
                myRow?.Deposit ?? 0,
                myRow?.Balance ?? 0,
                me.MonthlyRent),
            ByCategory(approved),
            approved
                .GroupBy(e => e.Date)
                .OrderBy(g => g.Key)
                .Select(g => new DailySpend(g.Key, g.Sum(e => e.Total)))
                .ToList(),
            settlement.Members);
    }

    private async Task<int?> MealsTodayAsync(Guid userId, Guid messId, int year, int month, CancellationToken cancellationToken)
    {
        var today = LocalTime.Today(timeProvider);
        if (today.Year != year || today.Month != month)
        {
            return null;
        }

        var board = await mealService.GetBoardAsync(userId, messId, year, month, cancellationToken);
        return board.Members.SelectMany(m => m.Days).Where(d => d.Date == today).Sum(d => d.Count);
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
