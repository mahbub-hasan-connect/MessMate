using MessMate.Api.Extensions;
using MessMate.Application.Features.Profiles;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MessMate.Api.Controllers;

/// <summary>Personal profile info: name, contacts, guardian (FR-REG-02). Requires a signed-in user.</summary>
/// <param name="profileService">The use-case service this controller delegates to.</param>
[ApiController]
[Route("api/profile")]
[Authorize]
public sealed class ProfileController(ProfileService profileService) : ControllerBase
{
    /// <summary>Creates the signed-in user's profile (400 if it already exists: changes go through the Manager).</summary>
    [HttpPost]
    public async Task<ActionResult<ProfileResponse>> Submit(
        SubmitProfileRequest request,
        CancellationToken cancellationToken) =>
        Ok(await profileService.SubmitAsync(User.GetUserId(), request, cancellationToken));

    /// <summary>Returns the signed-in user's profile, or 404 if none has been submitted yet.</summary>
    [HttpGet]
    public async Task<ActionResult<ProfileResponse>> GetOwn(CancellationToken cancellationToken)
    {
        var response = await profileService.GetByUserIdAsync(User.GetUserId(), cancellationToken);
        return response is null ? NotFound() : Ok(response);
    }
}
