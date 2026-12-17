using MessMate.Domain.Entities;

namespace MessMate.Application.Features.Deposits;

// Request and response shapes for the deposit endpoints.

/// <summary>Body of "record a deposit".</summary>
/// <param name="MemberId">The member who gave the money.</param>
/// <param name="Amount">Amount in BDT.</param>
/// <param name="Date">The day the money was given.</param>
/// <param name="Note">Optional note.</param>
public sealed record RecordDepositRequest(
    Guid MemberId,
    decimal Amount,
    DateOnly Date,
    string? Note);

/// <summary>One deposit.</summary>
/// <param name="DepositId">Deposit id.</param>
/// <param name="MemberId">The member who gave the money.</param>
/// <param name="MemberName">That member's name.</param>
/// <param name="Amount">Amount in BDT.</param>
/// <param name="Date">The day the money was given.</param>
/// <param name="Note">Optional note.</param>
public sealed record DepositResponse(
    Guid DepositId,
    Guid MemberId,
    string MemberName,
    decimal Amount,
    DateOnly Date,
    string? Note)
{
    internal static DepositResponse From(Deposit deposit, string memberName) => new(
        deposit.Id, deposit.MessMemberId, memberName, deposit.Amount, deposit.Date, deposit.Note);
}

/// <summary>All deposits of a month and their total.</summary>
/// <param name="Year">Year.</param>
/// <param name="Month">Month (1-12).</param>
/// <param name="Total">Sum of all deposits.</param>
/// <param name="Deposits">The deposits, newest first.</param>
/// <param name="ByMember">How much each member deposited this month (current members always listed, even at 0), highest first.</param>
public sealed record DepositMonthResponse(
    int Year,
    int Month,
    decimal Total,
    IReadOnlyList<DepositResponse> Deposits,
    IReadOnlyList<MemberDepositTotal> ByMember);

/// <summary>One member's deposits in a month.</summary>
/// <param name="MemberId">The member.</param>
/// <param name="MemberName">Their name.</param>
/// <param name="Total">Sum of their deposits.</param>
/// <param name="Count">How many deposits.</param>
/// <param name="LastDate">Their latest deposit day, if any.</param>
public sealed record MemberDepositTotal(
    Guid MemberId,
    string MemberName,
    decimal Total,
    int Count,
    DateOnly? LastDate);
