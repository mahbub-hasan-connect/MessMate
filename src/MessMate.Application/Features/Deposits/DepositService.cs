using MessMate.Application.Common;
using MessMate.Application.Common.Exceptions;
using MessMate.Application.Common.Interfaces;
using MessMate.Domain.Common;
using MessMate.Domain.Entities;
using MessMate.Domain.Enums;

namespace MessMate.Application.Features.Deposits;

/// <summary>
/// Meal-fund deposits. Only the Manager records or removes them, because the Manager
/// is the one who actually receives the money. Every active member can see the list.
/// </summary>
public sealed class DepositService(
    IMessRepository messRepository,
    IMonthRepository monthRepository,
    IDepositRepository depositRepository,
    IAuditLogRepository auditLog,
    IMemberProfileRepository profileRepository,
    TimeProvider timeProvider)
{
    private DateTime NowUtc => timeProvider.GetUtcNow().UtcDateTime;

    /// <summary>Records money a member gave (Manager only).</summary>
    public async Task<DepositResponse> RecordAsync(
        Guid userId,
        Guid messId,
        RecordDepositRequest request,
        CancellationToken cancellationToken = default)
    {
        var mess = await messRepository.GetRequiredAsync(messId, cancellationToken);
        MessAccess.RequireManager(mess, userId);

        var member = mess.GetMember(request.MemberId);
        if (member.JoinedAtUtc is null)
        {
            throw new DomainException("Deposits can only be recorded for members who have moved in.");
        }

        if (request.Date > LocalTime.Today(timeProvider))
        {
            throw new DomainException("A deposit date cannot be in the future.");
        }

        var month = await monthRepository.GetOrOpenAsync(messId, request.Date.Year, request.Date.Month, cancellationToken);
        var deposit = Deposit.Record(month, member.Id, request.Amount, request.Date, request.Note, userId);
        depositRepository.Add(deposit);

        var name = await NameAsync(member, cancellationToken);
        Audit(deposit, userId, "DepositRecorded", null, Describe(deposit, name));

        await depositRepository.SaveChangesAsync(cancellationToken);
        return DepositResponse.From(deposit, name);
    }

    /// <summary>Removes a wrongly entered deposit while its month is still open (Manager only).</summary>
    public async Task DeleteAsync(Guid userId, Guid messId, Guid depositId, CancellationToken cancellationToken = default)
    {
        var mess = await messRepository.GetRequiredAsync(messId, cancellationToken);
        MessAccess.RequireManager(mess, userId);

        var deposit = await depositRepository.FindByIdAsync(depositId, cancellationToken);
        if (deposit is null || deposit.MessId != messId)
        {
            throw new NotFoundException("Deposit not found.");
        }

        var month = await monthRepository.FindByIdAsync(deposit.MonthPeriodId, cancellationToken)
            ?? throw new InvalidOperationException("A deposit's month is missing.");
        deposit.EnsureCanBeRemoved(month);

        var name = await NameAsync(mess.GetMember(deposit.MessMemberId), cancellationToken);
        Audit(deposit, userId, "DepositDeleted", Describe(deposit, name), null);

        depositRepository.Remove(deposit);
        await depositRepository.SaveChangesAsync(cancellationToken);
    }

    /// <summary>All deposits of a month. Any active member may view them.</summary>
    public async Task<DepositMonthResponse> ListMonthAsync(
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

        var period = await monthRepository.FindAsync(messId, year, month, cancellationToken);
        IReadOnlyList<Deposit> deposits = period is null
            ? []
            : await depositRepository.ListByMonthAsync(period.Id, cancellationToken);

        var userIdByMember = mess.Members.ToDictionary(m => m.Id, m => m.UserId);
        var listed = mess.Members
            .Where(m => m.Status == MembershipStatus.Active || deposits.Any(d => d.MessMemberId == m.Id))
            .ToList();
        var names = await profileRepository.GetNamesAsync(
            listed.Select(m => m.UserId).Concat(deposits.Select(d => userIdByMember[d.MessMemberId])),
            cancellationToken);

        var byMember = listed
            .Select(m =>
            {
                var own = deposits.Where(d => d.MessMemberId == m.Id).ToList();
                return new MemberDepositTotal(
                    m.Id,
                    names[m.UserId],
                    own.Sum(d => d.Amount),
                    own.Count,
                    own.Count == 0 ? null : own.Max(d => d.Date));
            })
            .OrderByDescending(t => t.Total)
            .ThenBy(t => t.MemberName, StringComparer.OrdinalIgnoreCase)
            .ToList();

        return new DepositMonthResponse(
            year,
            month,
            deposits.Sum(d => d.Amount),
            deposits
                .OrderByDescending(d => d.Date)
                .ThenByDescending(d => d.CreatedAtUtc)
                .Select(d => DepositResponse.From(d, names[userIdByMember[d.MessMemberId]]))
                .ToList(),
            byMember);
    }

    private async Task<string> NameAsync(MessMember member, CancellationToken cancellationToken) =>
        (await profileRepository.GetNamesAsync([member.UserId], cancellationToken))[member.UserId];

    private void Audit(Deposit deposit, Guid userId, string action, string? before, string? after) =>
        auditLog.Add(AuditLog.Record(deposit.MessId, userId, nameof(Deposit), deposit.Id, action, before, after, NowUtc));

    private static string Describe(Deposit deposit, string memberName) =>
        $"{memberName}, {deposit.Date:yyyy-MM-dd}: ৳{deposit.Amount:0.00}";
}
