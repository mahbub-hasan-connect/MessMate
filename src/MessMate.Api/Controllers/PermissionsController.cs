using MessMate.Api.Extensions;
using MessMate.Application.Features.Permissions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MessMate.Api.Controllers;

/// <summary>Edit permissions: request, grant, reject, revoke (FR-PERM-03).</summary>
/// <param name="permissionService">The use-case service this controller delegates to.</param>
[ApiController]
[Route("api/messes/{messId:guid}/permissions")]
[Authorize]
public sealed class PermissionsController(PermissionService permissionService) : ControllerBase
{
    /// <summary>Ask the Manager for edit rights to Meals, Bazar or Utility.</summary>
    [HttpPost]
    public async Task<ActionResult<PermissionResponse>> RequestPermission(
        Guid messId,
        RequestPermissionRequest request,
        CancellationToken cancellationToken) =>
        Ok(await permissionService.RequestAsync(User.GetUserId(), messId, request, cancellationToken));

    /// <summary>The Manager sees all requests; a member sees their own.</summary>
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<PermissionResponse>>> List(Guid messId, CancellationToken cancellationToken) =>
        Ok(await permissionService.ListAsync(User.GetUserId(), messId, cancellationToken));

    /// <summary>Grant a pending request, optionally with an expiry (Manager only).</summary>
    [HttpPost("{permissionId:guid}/grant")]
    public async Task<ActionResult<PermissionResponse>> Grant(
        Guid messId,
        Guid permissionId,
        GrantPermissionRequest request,
        CancellationToken cancellationToken) =>
        Ok(await permissionService.GrantAsync(User.GetUserId(), messId, permissionId, request, cancellationToken));

    /// <summary>Reject a pending request (Manager only).</summary>
    [HttpPost("{permissionId:guid}/reject")]
    public async Task<ActionResult<PermissionResponse>> Reject(
        Guid messId,
        Guid permissionId,
        RejectPermissionRequest request,
        CancellationToken cancellationToken) =>
        Ok(await permissionService.RejectAsync(User.GetUserId(), messId, permissionId, request, cancellationToken));

    /// <summary>Take back a granted permission (Manager only).</summary>
    [HttpPost("{permissionId:guid}/revoke")]
    public async Task<ActionResult<PermissionResponse>> Revoke(
        Guid messId,
        Guid permissionId,
        CancellationToken cancellationToken) =>
        Ok(await permissionService.RevokeAsync(User.GetUserId(), messId, permissionId, cancellationToken));
}
