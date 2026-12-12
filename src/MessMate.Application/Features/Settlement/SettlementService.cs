using MessMate.Application.Common;
using MessMate.Application.Common.Interfaces;
using MessMate.Application.Features.Meals;
using MessMate.Domain.Common;
using MessMate.Domain.Entities;
using MessMate.Domain.Enums;
using MessMate.Domain.Services;

namespace MessMate.Application.Features.Settlement;

/// <summary>
/// Month-end settlement: collects meals, approved bazar and deposits, lets
/// <see cref="SettlementCalculator"/> do the maths, and closes the month.
/// </summary>
/// <remarks>
/// Meal counts come from <see cref="MealService.GetBoardAsync"/>, so the settlement always
/// counts meals exactly the way the meal board shows them (the entered count for a day, otherwise the mess's auto count).
/// </remarks>
public sealed class SettlementService(
    IMessRepository messRepository,
    IMonthRepository monthRepository,
    IBazarRepository bazarRepository,
    IDepositRepository depositRepository,
    MealService mealService,
    IAuditLogRepository auditLog,
    TimeProvider timeProvider)
{
    /// <summary>
    /// The settlement of a month. Any active member may view it, but only the Manager sees
    /// every member's row; a normal member gets only their own row (the mess totals and meal
    /// rate are the same for both).
    /// </summary>
    public async Task<SettlementResponse> GetAsync(
        Guid userId,
        Guid messId,
        int year,
        int month,
        CancellationToken cancellationToken = default)
    {
        var mess = await messRepository.GetRequiredAsync(messId, cancellationToken);
        var me = MessAccess.RequireActiveMember(mess, userId);

        var settlement = await BuildAsync(userId, messId, year, month, cancellationToken);
        return me.Role == MemberRole.Manager
            ? settlement
            : settlement with { Members = settlement.Members.Where(m => m.MemberId == me.Id).ToList() };
    }

    /// <summary>
    /// Closes a finished month (Manager only): fixes the meal rate and locks the month's
    /// meals, bazar and deposits. Allowed only after the month has ended and when no bazar
    /// entry is still waiting for approval.
    /// </summary>
    public async Task<SettlementResponse> CloseMonthAsync(
        Guid userId,
        Guid messId,
        CloseMonthRequest request,
        CancellationToken cancellationToken = default)
    {
        var mess = await messRepository.GetRequiredAsync(messId, cancellationToken);
        MessAccess.RequireManager(mess, userId);

        var period = await monthRepository.GetOrOpenAsync(messId, request.Year, request.Month, cancellationToken);
        period.EnsureOpen();

        if (LocalTime.Today(timeProvider) <= period.LastDay)
        {
            throw new DomainException($"{period.FirstDay:MMMM yyyy} has not ended yet, so it cannot be closed.");
        }

        var settlement = await BuildAsync(userId, messId, request.Year, request.Month, cancellationToken);
        if (settlement.PendingBazarCount > 0)
        {
            throw new DomainException(
                $"{settlement.PendingBazarCount} bazar entries are still pending. Approve or reject them before closing the month.");
        }

        var nowUtc = timeProvider.GetUtcNow().UtcDateTime;
        period.Close(settlement.MealRate, nowUtc);

        auditLog.Add(AuditLog.Record(
            messId,
            userId,
            nameof(MonthPeriod),
            period.Id,
            "MonthClosed",
            null,
            $"{period.FirstDay:MMMM yyyy}: bazar ৳{settlement.TotalBazar:0.00}, {settlement.TotalMeals} meals, rate ৳{settlement.MealRate:0.00}",
            nowUtc));

        await monthRepository.SaveChangesAsync(cancellationToken);
        return settlement with { Status = MonthStatus.Closed };
    }

    private async Task<SettlementResponse> BuildAsync(
        Guid userId,
        Guid messId,
        int year,
        int month,
        CancellationToken cancellationToken)
    {
        // The board also validates year/month and lists everyone who lived here that month.
        var board = await mealService.GetBoardAsync(userId, messId, year, month, cancellationToken);
        var period = await monthRepository.FindAsync(messId, year, month, cancellationToken);

        IReadOnlyList<BazarEntry> bazar = [];
        IReadOnlyList<Deposit> deposits = [];
        if (period is not null)
        {
            bazar = await bazarRepository.ListByMonthAsync(period.Id, cancellationToken);
            deposits = await depositRepository.ListByMonthAsync(period.Id, cancellationToken);
        }

        var approvedBazar = bazar.Where(e => e.Status == BazarStatus.Approved).Sum(e => e.Total);
        var pending = bazar.Where(e => e.Status == BazarStatus.Pending).ToList();
        var depositByMember = deposits
            .GroupBy(d => d.MessMemberId)
            .ToDictionary(g => g.Key, g => g.Sum(d => d.Amount));

        // MealsToDate, not TotalMeals: future days of an open month have not been eaten yet.
        var usage = board.Members
            .Select(m => new MemberUsage(m.MemberId, m.MealsToDate, depositByMember.GetValueOrDefault(m.MemberId)))
            .ToList();

        var result = SettlementCalculator.Calculate(approvedBazar, usage);
        var names = board.Members.ToDictionary(m => m.MemberId, m => m.FullName);
        var totalDeposits = deposits.Sum(d => d.Amount);

        return new SettlementResponse(
            year,
            month,
            period?.Status ?? MonthStatus.Open,
            result.TotalBazar,
            pending.Sum(e => e.Total),
            pending.Count,
            result.TotalMeals,
            period?.MealRate ?? result.MealRate,
            totalDeposits,
            totalDeposits - result.TotalBazar,
            result.Members
                .Select(r => new MemberSettlementRow(r.MemberId, names[r.MemberId], r.Meals, r.MealCost, r.Deposit, r.Balance))
                .ToList());
    }
}
