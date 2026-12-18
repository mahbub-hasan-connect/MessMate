using MessMate.Domain.Enums;

namespace MessMate.Application.Features.Bills;

// Request and response shapes for the bill endpoints.

/// <summary>A custom amount for one member.</summary>
/// <param name="MemberId">The member.</param>
/// <param name="Amount">What they pay of this bill.</param>
public sealed record BillShareRequest(Guid MemberId, decimal Amount);

/// <summary>Body of "record a shared bill".</summary>
/// <param name="Category">What kind of bill it is (Rent for the flat rent).</param>
/// <param name="Amount">Total amount in BDT, for the whole mess.</param>
/// <param name="Date">A day inside the month the bill counts for.</param>
/// <param name="Note">Optional note.</param>
/// <param name="FixedShares">
/// Optional custom amounts for some members (e.g. more rent for the master bedroom). Everyone
/// else shares the rest equally. Leave empty to split the whole bill equally.
/// </param>
/// <param name="CustomName">The bill's own name when Category is Custom, e.g. "Cleaning" or "Security".</param>
public sealed record RecordBillRequest(
    BillCategory Category,
    decimal Amount,
    DateOnly Date,
    string? Note,
    IReadOnlyList<BillShareRequest>? FixedShares = null,
    string? CustomName = null);

/// <summary>A member's custom amount, with their name.</summary>
public sealed record BillShareResponse(Guid MemberId, string FullName, decimal Amount);

/// <summary>One shared bill (Manager view).</summary>
/// <param name="BillId">Bill id.</param>
/// <param name="Category">What kind of bill it is.</param>
/// <param name="Amount">Total amount in BDT.</param>
/// <param name="Date">The day it was recorded for.</param>
/// <param name="Note">Optional note.</param>
/// <param name="IsCustomSplit">True when some members have a custom amount.</param>
/// <param name="FixedShares">The custom amounts (empty: split equally).</param>
/// <param name="CustomName">The name of a Custom bill, e.g. "Cleaning"; null for the other kinds.</param>
public sealed record BillResponse(
    Guid BillId,
    BillCategory Category,
    decimal Amount,
    DateOnly Date,
    string? Note,
    bool IsCustomSplit,
    IReadOnlyList<BillShareResponse> FixedShares,
    string? CustomName = null);

/// <summary>The whole mess's total of one kind of bill.</summary>
/// <param name="Category">The kind of bill.</param>
/// <param name="Total">The total in BDT.</param>
/// <param name="CustomName">The name of a Custom bill (each name is its own kind); null for the other kinds.</param>
public sealed record CategoryTotal(BillCategory Category, decimal Total, string? CustomName = null);

/// <summary>A month's bills (Manager only): the totals board and every bill.</summary>
/// <param name="Year">Year.</param>
/// <param name="Month">Month (1-12).</param>
/// <param name="Total">Sum of all bills.</param>
/// <param name="Categories">Total per kind of bill (flat rent first).</param>
/// <param name="Bills">The bills, newest first.</param>
/// <param name="Payments">Every bill payment recorded this month, oldest first.</param>
public sealed record BillMonthResponse(
    int Year,
    int Month,
    decimal Total,
    IReadOnlyList<CategoryTotal> Categories,
    IReadOnlyList<BillResponse> Bills,
    IReadOnlyList<BillPaymentResponse> Payments);

/// <summary>Whether a member has paid their rent and bills for a month.</summary>
public enum BillPaymentStatus
{
    /// <summary>No bills this month.</summary>
    NoBills = 0,

    /// <summary>Nothing paid yet.</summary>
    Due = 1,

    /// <summary>Part of it paid.</summary>
    PartlyPaid = 2,

    /// <summary>Everything paid.</summary>
    Paid = 3
}

/// <summary>One member's share of one kind of bill.</summary>
/// <param name="Category">The category.</param>
/// <param name="Share">The member's share.</param>
/// <param name="IsCustom">True when the Manager set a custom amount for this member.</param>
/// <param name="CustomName">The name of a Custom bill (each name is its own kind); null for the other kinds.</param>
public sealed record MemberBillShare(BillCategory Category, decimal Share, bool IsCustom, string? CustomName = null);

/// <summary>One payment towards a month's bills.</summary>
public sealed record BillPaymentResponse(Guid PaymentId, Guid MemberId, string FullName, decimal Amount, DateOnly Date, string? Note);

/// <summary>One resident's rent and bills for a month, as the Manager sees them.</summary>
/// <param name="MemberId">The member.</param>
/// <param name="FullName">Their name.</param>
/// <param name="Shares">Their share of each kind of bill this month.</param>
/// <param name="Total">All shares together.</param>
/// <param name="Paid">What they paid towards this month's bills.</param>
/// <param name="Due">Total − paid (0 when fully paid).</param>
/// <param name="Status">Paid, partly paid or due.</param>
public sealed record MemberBillsRow(
    Guid MemberId,
    string FullName,
    IReadOnlyList<MemberBillShare> Shares,
    decimal Total,
    decimal Paid,
    decimal Due,
    BillPaymentStatus Status);

/// <summary>
/// The signed-in member's own rent and bills for a month. It shows only their own shares,
/// never other members' amounts. The meal account (meal cost, deposit) is on the dashboard.
/// </summary>
/// <param name="Year">Year.</param>
/// <param name="Month">Month (1-12).</param>
/// <param name="Lines">My share of each kind of bill.</param>
/// <param name="Total">All my shares.</param>
/// <param name="Paid">What I paid.</param>
/// <param name="Due">What I still owe.</param>
/// <param name="Status">Paid, partly paid or due.</param>
/// <param name="Payments">My payments for this month.</param>
public sealed record MyBillsResponse(
    int Year,
    int Month,
    IReadOnlyList<MemberBillShare> Lines,
    decimal Total,
    decimal Paid,
    decimal Due,
    BillPaymentStatus Status,
    IReadOnlyList<BillPaymentResponse> Payments);

/// <summary>Body of "record a bill payment".</summary>
/// <param name="MemberId">Who paid.</param>
/// <param name="Year">Year of the bills being paid.</param>
/// <param name="Month">Month of the bills being paid.</param>
/// <param name="Amount">Amount paid; leave empty to record everything they still owe for that month.</param>
/// <param name="Date">The day the money was received.</param>
/// <param name="Note">Optional note, e.g. "bKash".</param>
public sealed record RecordBillPaymentRequest(Guid MemberId, int Year, int Month, decimal? Amount, DateOnly Date, string? Note);

/// <summary>Body of "copy last month's bills into this month".</summary>
/// <param name="Year">The month to fill (year).</param>
/// <param name="Month">The month to fill (1-12).</param>
public sealed record CopyBillsRequest(int Year, int Month);
