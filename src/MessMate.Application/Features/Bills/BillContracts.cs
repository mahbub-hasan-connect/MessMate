using MessMate.Domain.Entities;
using MessMate.Domain.Enums;

namespace MessMate.Application.Features.Bills;

// Request and response shapes for the bill endpoints.

/// <summary>Body of "record a shared bill".</summary>
/// <param name="Category">What kind of bill it is.</param>
/// <param name="Amount">Total amount in BDT, for the whole mess.</param>
/// <param name="Date">A day inside the month the bill counts for.</param>
/// <param name="Note">Optional note.</param>
public sealed record RecordBillRequest(
    BillCategory Category,
    decimal Amount,
    DateOnly Date,
    string? Note);

/// <summary>One shared bill.</summary>
/// <param name="BillId">Bill id.</param>
/// <param name="Category">What kind of bill it is.</param>
/// <param name="Amount">Total amount in BDT.</param>
/// <param name="Date">The day it was recorded for.</param>
/// <param name="Note">Optional note.</param>
public sealed record BillResponse(
    Guid BillId,
    BillCategory Category,
    decimal Amount,
    DateOnly Date,
    string? Note)
{
    internal static BillResponse From(Bill bill) => new(bill.Id, bill.Category, bill.Amount, bill.Date, bill.Note);
}

/// <summary>All shared bills of a month and their total.</summary>
/// <param name="Year">Year.</param>
/// <param name="Month">Month (1-12).</param>
/// <param name="Total">Sum of all bills.</param>
/// <param name="Bills">The bills, newest first.</param>
public sealed record BillMonthResponse(
    int Year,
    int Month,
    decimal Total,
    IReadOnlyList<BillResponse> Bills);

/// <summary>One bill category on "my bills".</summary>
/// <param name="Category">The category.</param>
/// <param name="Total">The whole mess's total for this category in the month.</param>
/// <param name="MyShare">My equal share of it.</param>
public sealed record MyBillLine(BillCategory Category, decimal Total, decimal MyShare);

/// <summary>One member's share of one bill category.</summary>
/// <param name="Category">The category.</param>
/// <param name="Share">The member's share.</param>
public sealed record MemberBillShare(BillCategory Category, decimal Share);

/// <summary>One resident's non-meal costs for a month, as the Manager sees them.</summary>
/// <param name="MemberId">The member.</param>
/// <param name="FullName">Their name.</param>
/// <param name="Rent">Their room rent.</param>
/// <param name="Shares">Their share of each bill category that has bills this month.</param>
/// <param name="Total">Rent plus all shares.</param>
public sealed record MemberBillsRow(
    Guid MemberId,
    string FullName,
    decimal Rent,
    IReadOnlyList<MemberBillShare> Shares,
    decimal Total);

/// <summary>
/// The signed-in member's non-meal costs for a month: room rent plus an equal share of
/// every shared bill. The meal account (meal cost, deposit, balance) is on the dashboard.
/// </summary>
/// <param name="Year">Year.</param>
/// <param name="Month">Month (1-12).</param>
/// <param name="ResidentCount">How many members lived in the mess that month (bills are split among them).</param>
/// <param name="Rent">My room rent for the month (0 if I did not live here that month).</param>
/// <param name="Lines">Each bill category's total and my share.</param>
/// <param name="OtherBillsTotal">Rent plus all my shares.</param>
public sealed record MyBillsResponse(
    int Year,
    int Month,
    int ResidentCount,
    decimal Rent,
    IReadOnlyList<MyBillLine> Lines,
    decimal OtherBillsTotal);
