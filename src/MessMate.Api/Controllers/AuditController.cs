using MessMate.Api.Extensions;
using MessMate.Application.Features.Audit;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MessMate.Api.Controllers;

/// <summary>The mess's change history (Manager only).</summary>
/// <param name="auditService">The use-case service this controller delegates to.</param>
[ApiController]
[Route("api/messes/{messId:guid}/audit")]
[Authorize]
public sealed class AuditController(AuditService auditService) : ControllerBase
{
    /// <summary>The most recent changes, newest first.</summary>
    /// <param name="messId">The mess.</param>
    /// <param name="take">How many lines (1–200, default 50).</param>
    /// <param name="cancellationToken">Cancelled if the client disconnects.</param>
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<AuditEntryResponse>>> GetRecent(
        Guid messId,
        [FromQuery] int take = 50,
        CancellationToken cancellationToken = default) =>
        Ok(await auditService.GetRecentAsync(User.GetUserId(), messId, take, cancellationToken));
}
