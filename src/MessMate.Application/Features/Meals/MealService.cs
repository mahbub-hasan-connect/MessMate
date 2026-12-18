using System.Globalization;
using MessMate.Application.Common;
using MessMate.Application.Common.Exceptions;
using MessMate.Application.Common.Interfaces;
using MessMate.Domain.Common;
using MessMate.Domain.Entities;
using MessMate.Domain.Enums;

namespace MessMate.Application.Features.Meals;

/// <summary>
/// Daily meal counts and the monthly meal board (FR-MEAL-01 to 05, FR-PERM-02).
/// A day counts the entered (custom) count if there is one, otherwise the mess's
/// optional auto count (<see cref="Mess.AutoMealsPerDay"/>, 0 when off).
/// </summary>
/// <remarks>
/// Who may change a day's meals:
/// <list type="bullet">
/// <item>Any active member — their <b>own</b> meals, for days whose cut-off has not passed (FR-MEAL-03/04).</item>
/// <item>The Manager and co-hosts — anyone's meals, any day of an open month (FR-MEAL-05).</item>
/// <item>A member holding an active <b>Meals</b> edit permission — same as the Manager (FR-PERM-03).</item>
/// </list>
/// Every actual change is written to the audit log in the same save (FR-SYS-01).
/// </remarks>
public sealed class MealService(
    IMessRepository messRepository,
    IMonthRepository monthRepository,
    IMealRepository mealRepository,
    IEditPermissionRepository permissionRepository,
    IAuditLogRepository auditLog,
    IMemberProfileRepository profileRepository,
    TimeProvider timeProvider)
{
    /// <summary>Most days one request can change (a month's worth).</summary>
    public const int MaxDaysPerChange = 31;

    /// <summary>How far ahead meals can be planned.</summary>
    public const int MaxDaysAhead = 90;

    /// <summary>
    /// Sets one member's meal count for every day in a range — the single operation behind
    /// entering meals (a count of 0 means no meals that day).
    /// </summary>
    /// <returns>The resulting meals for each day in the range.</returns>
    public async Task<IReadOnlyList<DayMealsResponse>> SetMealsAsync(
        Guid userId,
        Guid messId,
        SetMealsRequest request,
        CancellationToken cancellationToken = default)
    {
        var mess = await messRepository.GetRequiredAsync(messId, cancellationToken);
        var caller = MessAccess.RequireActiveMember(mess, userId);
        var target = request.MemberId is { } memberId ? mess.GetMember(memberId) : caller;

        var nowLocal = LocalTime.Now(timeProvider);
        var nowUtc = timeProvider.GetUtcNow().UtcDateTime;
        var count = MealEntry.EnsureValidCount(request.Count);

        EnsureValidRange(request.From, request.To, DateOnly.FromDateTime(nowLocal));
        EnsureWithinMembership(target, request.From, request.To);
        await EnsureMayEditAsync(mess, caller, target, request.From, nowLocal, nowUtc, cancellationToken);

        var months = await LoadOrOpenMonthsAsync(messId, request.From, request.To, cancellationToken);
        var existing = (await mealRepository.ListEntriesAsync(messId, request.From, request.To, target.Id, cancellationToken))
            .ToDictionary(e => e.Date);
        var targetName = (await profileRepository.GetNamesAsync([target.UserId], cancellationToken))[target.UserId];

        var result = new List<DayMealsResponse>();
        for (var date = request.From; date <= request.To; date = date.AddDays(1))
        {
            var month = months[(date.Year, date.Month)];
            month.EnsureOpen();

            ApplyCount(mess, userId, month, target, targetName, existing.GetValueOrDefault(date), date, count, nowUtc);
            result.Add(new DayMealsResponse(date, count, IsCustom: true));
        }

        await mealRepository.SaveChangesAsync(cancellationToken);
        return result;
    }

    /// <summary>
    /// Stores one member's entered count for one day and audits it. An entered count is always
    /// stored (even when it equals the auto count), so it stays marked as custom and keeps
    /// winning if the Manager later changes the auto count. Unchanged counts are not audited.
    /// </summary>
    private void ApplyCount(
        Mess mess,
        Guid userId,
        MonthPeriod month,
        MessMember target,
        string targetName,
        MealEntry? entry,
        DateOnly date,
        decimal count,
        DateTime nowUtc)
    {
        string before;
        if (entry is null)
        {
            entry = MealEntry.Create(target.Id, month, date, count);
            mealRepository.AddEntry(entry);
            before = $"auto {mess.AutoMealsPerDay}";
        }
        else if (entry.Count != count)
        {
            before = entry.Count.ToString(CultureInfo.InvariantCulture);
            entry.Change(month, count);
        }
        else
        {
            return;
        }

        auditLog.Add(AuditLog.Record(
            mess.Id,
            userId,
            nameof(MealEntry),
            entry.Id,
            "MealsChanged",
            $"{targetName}, {date:yyyy-MM-dd}: {before}",
            $"{targetName}, {date:yyyy-MM-dd}: {count}",
            nowUtc));
    }

    /// <summary>
    /// Sets the meal counts of several members for one day in a single save — the Manager's
    /// "daily entry" sheet. Each row follows the same rules as <see cref="SetMealsAsync"/>:
    /// a normal member may only set their own row before the cut-off; the Manager or a
    /// Meals-permission holder may set anyone. Every row is checked before anything changes,
    /// so one bad row rejects the whole request.
    /// </summary>
    /// <returns>The saved count of each row.</returns>
    public async Task<IReadOnlyList<MemberDayMealsResponse>> SetDayAsync(
        Guid userId,
        Guid messId,
        SetDayMealsRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        var mess = await messRepository.GetRequiredAsync(messId, cancellationToken);
        var caller = MessAccess.RequireActiveMember(mess, userId);

        var nowLocal = LocalTime.Now(timeProvider);
        var nowUtc = timeProvider.GetUtcNow().UtcDateTime;
        var date = request.Date;
        var entries = request.Entries ?? [];

        if (entries.Count == 0)
        {
            throw new DomainException("Enter at least one member's meals.");
        }

        if (entries.Select(e => e.MemberId).Distinct().Count() != entries.Count)
        {
            throw new DomainException("Each member can appear only once.");
        }

        EnsureValidRange(date, date, DateOnly.FromDateTime(nowLocal));

        // Check every row first, so nothing is saved when one row is not allowed.
        var rows = new List<(MessMember Target, decimal Count)>();
        foreach (var row in entries)
        {
            var target = mess.GetMember(row.MemberId);
            var count = MealEntry.EnsureValidCount(row.Count);
            EnsureWithinMembership(target, date, date);
            await EnsureMayEditAsync(mess, caller, target, date, nowLocal, nowUtc, cancellationToken);
            rows.Add((target, count));
        }

        var month = await monthRepository.GetOrOpenAsync(messId, date.Year, date.Month, cancellationToken);
        month.EnsureOpen();

        var existing = (await mealRepository.ListEntriesAsync(messId, date, date, null, cancellationToken))
            .ToDictionary(e => e.MessMemberId);
        var names = await profileRepository.GetNamesAsync(rows.Select(r => r.Target.UserId), cancellationToken);

        foreach (var (target, count) in rows)
        {
            ApplyCount(mess, userId, month, target, names[target.UserId], existing.GetValueOrDefault(target.Id), date, count, nowUtc);
        }

        await mealRepository.SaveChangesAsync(cancellationToken);
        return rows.Select(r => new MemberDayMealsResponse(r.Target.Id, r.Count, IsCustom: true)).ToList();
    }

    /// <summary>
    /// The month's meal board: every member who lived in the mess that month, their meals per
    /// day (the entered count, or the auto count), and totals. Any active member may view it.
    /// </summary>
    public async Task<MealBoardResponse> GetBoardAsync(
        Guid userId,
        Guid messId,
        int year,
        int month,
        CancellationToken cancellationToken = default)
    {
        if (year is < 2000 or > 2100 || month is < 1 or > 12)
        {
            throw new DomainException("Invalid month.");
        }

        var mess = await messRepository.GetRequiredAsync(messId, cancellationToken);
        MessAccess.RequireActiveMember(mess, userId);

        var firstDay = new DateOnly(year, month, 1);
        var lastDay = firstDay.AddMonths(1).AddDays(-1);
        var today = LocalTime.Today(timeProvider);

        var period = await monthRepository.FindAsync(messId, year, month, cancellationToken);
        var entries = (await mealRepository.ListEntriesAsync(messId, firstDay, lastDay, null, cancellationToken))
            .ToDictionary(e => (e.MessMemberId, e.Date));

        // Who lived here this month, and for which days of it.
        // Note: re-applying after leaving currently clears the old join/leave dates
        // (MessMember.Reapply), so a returning member's earlier months need a
        // membership-history table later; fine for Phase 1.
        var residents = mess.Members
            .Where(m => m.JoinedAtUtc is not null && m.Status is MembershipStatus.Active or MembershipStatus.Left)
            .Select(m => (
                Member: m,
                From: Max(LocalTime.ToLocalDate(m.JoinedAtUtc!.Value), firstDay),
                To: m.LeftAtUtc is { } left ? Min(LocalTime.ToLocalDate(left), lastDay) : lastDay))
            .Where(r => r.From <= r.To)
            .OrderByDescending(r => r.Member.Role) // Manager first
            .ThenBy(r => r.Member.JoinedAtUtc)
            .ToList();

        var names = await profileRepository.GetNamesAsync(residents.Select(r => r.Member.UserId), cancellationToken);

        var rows = residents
            .Select(r =>
            {
                var days = new List<DayMealsResponse>();
                for (var date = r.From; date <= r.To; date = date.AddDays(1))
                {
                    // A stored (custom) count always wins; otherwise the mess's auto count (0 when off).
                    days.Add(entries.TryGetValue((r.Member.Id, date), out var entry)
                        ? new DayMealsResponse(date, entry.Count, IsCustom: true)
                        : new DayMealsResponse(date, mess.AutoMealsPerDay, IsCustom: false));
                }

                return new MemberMealsRow(
                    r.Member.Id,
                    names[r.Member.UserId],
                    days.Sum(d => d.Count),
                    days.Where(d => d.Date <= today).Sum(d => d.Count),
                    days);
            })
            .ToList();

        return new MealBoardResponse(
            year,
            month,
            period?.Status ?? MonthStatus.Open,
            rows.Sum(r => r.TotalMeals),
            rows.Sum(r => r.MealsToDate),
            rows);
    }

    private static void EnsureValidRange(DateOnly from, DateOnly to, DateOnly today)
    {
        if (from > to)
        {
            throw new DomainException("'From' must be on or before 'To'.");
        }

        if (to.DayNumber - from.DayNumber + 1 > MaxDaysPerChange)
        {
            throw new DomainException($"You can change at most {MaxDaysPerChange} days at once.");
        }

        if (to > today.AddDays(MaxDaysAhead))
        {
            throw new DomainException($"Meals can be planned at most {MaxDaysAhead} days ahead.");
        }
    }

    private static void EnsureWithinMembership(MessMember target, DateOnly from, DateOnly to)
    {
        if (target.JoinedAtUtc is not { } joinedUtc)
        {
            throw new DomainException("Meals can only be recorded for members who have moved in.");
        }

        var joined = LocalTime.ToLocalDate(joinedUtc);
        if (from < joined)
        {
            throw new DomainException($"This member moved in on {joined:dd MMM yyyy}; earlier days cannot have meals.");
        }

        if (target.LeftAtUtc is { } leftUtc && to > LocalTime.ToLocalDate(leftUtc))
        {
            throw new DomainException($"This member left on {LocalTime.ToLocalDate(leftUtc):dd MMM yyyy}; later days cannot have meals.");
        }
    }

    /// <summary>Applies the who-may-edit rules described on the class.</summary>
    private async Task EnsureMayEditAsync(
        Mess mess,
        MessMember caller,
        MessMember target,
        DateOnly from,
        DateTime nowLocal,
        DateTime nowUtc,
        CancellationToken cancellationToken)
    {
        var isOwnMeals = target.Id == caller.Id;

        // 'from' is the earliest day, so its deadline is the earliest one in the range.
        if (isOwnMeals && mess.CanSelfServeMeals(from, nowLocal))
        {
            return;
        }

        // The Manager and co-hosts keep the meal board up to date for everyone.
        if (caller.Role == MemberRole.Manager || caller.IsCoHost)
        {
            return;
        }

        if (await permissionRepository.HasActivePermissionAsync(
                mess.Id, caller.Id, PermissionArea.Meals, nowUtc, cancellationToken))
        {
            return;
        }

        throw new ForbiddenAccessException(isOwnMeals
            ? $"The deadline to change meals for {from:dd MMM} was {mess.MealChangeDeadline(from):dd MMM, h:mm tt}. " +
              "Ask the Manager to change it, or request Meals edit permission."
            : "Only the Manager, a co-host, or a member with Meals edit permission can change another member's meals.");
    }

    /// <summary>Loads every month the range touches, opening any that do not exist yet.</summary>
    private async Task<Dictionary<(int Year, int Month), MonthPeriod>> LoadOrOpenMonthsAsync(
        Guid messId,
        DateOnly from,
        DateOnly to,
        CancellationToken cancellationToken)
    {
        var months = new Dictionary<(int, int), MonthPeriod>();

        for (var first = new DateOnly(from.Year, from.Month, 1); first <= to; first = first.AddMonths(1))
        {
            months[(first.Year, first.Month)] =
                await monthRepository.GetOrOpenAsync(messId, first.Year, first.Month, cancellationToken);
        }

        return months;
    }

    private static DateOnly Max(DateOnly a, DateOnly b) => a > b ? a : b;

    private static DateOnly Min(DateOnly a, DateOnly b) => a < b ? a : b;
}
