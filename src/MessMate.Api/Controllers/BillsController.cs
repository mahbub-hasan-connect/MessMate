using MessMate.Api.Extensions;
using MessMate.Application.Features.Bills;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MessMate.Api.Controllers;

/// <summary>
/// Shared bills (flat rent, electricity, gas, cook, ...) and payments. The Manager records them and
/// sees everyone's shares; a member sees only their own shares and payment status.
/// </summary>
/// <param name="billService">The use-case service this controller delegates to.</param>
[ApiController]
[Route("api/messes/{messId:guid}/bills")]
[Authorize]
public sealed class BillsController(BillService billService) : ControllerBase
{
    /// <summary>A month's bills: total per kind of bill and every bill with its split (Manager only).</summary>
    [HttpGet]
    public async Task<ActionResult<BillMonthResponse>> ListMonth(
        Guid messId,
        [FromQuery] int year,
        [FromQuery] int month,
        CancellationToken cancellationToken) =>
        Ok(await billService.ListMonthAsync(User.GetUserId(), messId, year, month, cancellationToken));

    /// <summary>My share of each kind of bill for a month, my payments and whether I have paid.</summary>
    [HttpGet("mine")]
    public async Task<ActionResult<MyBillsResponse>> Mine(
        Guid messId,
        [FromQuery] int year,
        [FromQuery] int month,
        CancellationToken cancellationToken) =>
        Ok(await billService.GetMineAsync(User.GetUserId(), messId, year, month, cancellationToken));

    /// <summary>Every resident's shares, paid and due for a month (Manager only).</summary>
    [HttpGet("members")]
    public async Task<ActionResult<IReadOnlyList<MemberBillsRow>>> Members(
        Guid messId,
        [FromQuery] int year,
        [FromQuery] int month,
        CancellationToken cancellationToken) =>
        Ok(await billService.GetMembersAsync(User.GetUserId(), messId, year, month, cancellationToken));

    /// <summary>Records a shared bill, split equally or with custom amounts for some members (Manager only).</summary>
    [HttpPost]
    public async Task<ActionResult<BillResponse>> Record(
        Guid messId,
        RecordBillRequest request,
        CancellationToken cancellationToken) =>
        Ok(await billService.RecordAsync(User.GetUserId(), messId, request, cancellationToken));

    /// <summary>Removes a wrongly entered bill while its month is open (Manager only).</summary>
    [HttpDelete("{billId:guid}")]
    public async Task<IActionResult> Delete(Guid messId, Guid billId, CancellationToken cancellationToken)
    {
        await billService.DeleteAsync(User.GetUserId(), messId, billId, cancellationToken);
        return NoContent();
    }

    /// <summary>Copies last month's bills into an empty month (Manager only).</summary>
    [HttpPost("copy-previous")]
    public async Task<ActionResult<IReadOnlyList<BillResponse>>> CopyPrevious(
        Guid messId,
        CopyBillsRequest request,
        CancellationToken cancellationToken) =>
        Ok(await billService.CopyPreviousMonthAsync(User.GetUserId(), messId, request, cancellationToken));

    /// <summary>Records what a member paid towards a month's rent and bills; no amount = everything due (Manager only).</summary>
    [HttpPost("payments")]
    public async Task<ActionResult<BillPaymentResponse>> RecordPayment(
        Guid messId,
        RecordBillPaymentRequest request,
        CancellationToken cancellationToken) =>
        Ok(await billService.RecordPaymentAsync(User.GetUserId(), messId, request, cancellationToken));

    /// <summary>Removes a wrongly recorded payment (Manager only).</summary>
    [HttpDelete("payments/{paymentId:guid}")]
    public async Task<IActionResult> DeletePayment(Guid messId, Guid paymentId, CancellationToken cancellationToken)
    {
        await billService.DeletePaymentAsync(User.GetUserId(), messId, paymentId, cancellationToken);
        return NoContent();
    }
}
