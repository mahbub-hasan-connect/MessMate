using Microsoft.AspNetCore.Mvc;

namespace MessMate.Api.Controllers;

/// <summary>
/// Simple endpoint to confirm the API is running.
/// Useful for a quick check in Swagger and, later, for hosting health probes.
/// </summary>
[ApiController]
[Route("api/[controller]")]
public sealed class StatusController(TimeProvider timeProvider) : ControllerBase
{
    /// <summary>Returns the API name and the current server time.</summary>
    /// <response code="200">The API is up.</response>
    [HttpGet]
    [ProducesResponseType<StatusResponse>(StatusCodes.Status200OK)]
    public ActionResult<StatusResponse> Get()
    {
        return Ok(new StatusResponse("MessMate API", "Running", timeProvider.GetUtcNow()));
    }

    /// <summary>Response body of <see cref="Get"/>.</summary>
    /// <param name="Name">Application name.</param>
    /// <param name="Status">Current state of the API.</param>
    /// <param name="ServerTimeUtc">Current server time in UTC.</param>
    public sealed record StatusResponse(string Name, string Status, DateTimeOffset ServerTimeUtc);
}
