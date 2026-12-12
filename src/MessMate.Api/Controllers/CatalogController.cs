using MessMate.Api.Extensions;
using MessMate.Application.Features.Bazar;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MessMate.Api.Controllers;

/// <summary>The mess's bazar item catalog (FR-BAZ-01/02/05/09).</summary>
/// <param name="catalogService">The use-case service this controller delegates to.</param>
[ApiController]
[Route("api/messes/{messId:guid}/catalog")]
[Authorize]
public sealed class CatalogController(CatalogService catalogService) : ControllerBase
{
    /// <summary>The catalog with last approved prices. Archived items only if asked.</summary>
    /// <param name="messId">The mess.</param>
    /// <param name="includeArchived">Also list archived items.</param>
    /// <param name="cancellationToken">Cancelled if the client disconnects.</param>
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<CatalogItemResponse>>> List(
        Guid messId,
        [FromQuery] bool includeArchived = false,
        CancellationToken cancellationToken = default) =>
        Ok(await catalogService.ListAsync(User.GetUserId(), messId, includeArchived, cancellationToken));

    /// <summary>Item names to suggest while typing a bazar line: catalog items plus names used before.</summary>
    [HttpGet("item-names")]
    public async Task<ActionResult<IReadOnlyList<ItemNameSuggestion>>> ItemNames(
        Guid messId,
        CancellationToken cancellationToken) =>
        Ok(await catalogService.ListItemNamesAsync(User.GetUserId(), messId, cancellationToken));

    /// <summary>Adds the starter list of common items the mess does not have yet (Manager only).</summary>
    [HttpPost("defaults")]
    public async Task<ActionResult<IReadOnlyList<CatalogItemResponse>>> AddDefaults(Guid messId, CancellationToken cancellationToken) =>
        Ok(await catalogService.AddDefaultsAsync(User.GetUserId(), messId, cancellationToken));

    /// <summary>Adds an item (Manager only).</summary>
    [HttpPost]
    public async Task<ActionResult<CatalogItemResponse>> Add(
        Guid messId,
        CatalogItemRequest request,
        CancellationToken cancellationToken) =>
        Ok(await catalogService.AddAsync(User.GetUserId(), messId, request, cancellationToken));

    /// <summary>Renames or re-categorises an item (Manager only).</summary>
    [HttpPut("{itemId:guid}")]
    public async Task<ActionResult<CatalogItemResponse>> Update(
        Guid messId,
        Guid itemId,
        CatalogItemRequest request,
        CancellationToken cancellationToken) =>
        Ok(await catalogService.UpdateAsync(User.GetUserId(), messId, itemId, request, cancellationToken));

    /// <summary>Hides an item from the picker (Manager only).</summary>
    [HttpPost("{itemId:guid}/archive")]
    public async Task<ActionResult<CatalogItemResponse>> Archive(Guid messId, Guid itemId, CancellationToken cancellationToken) =>
        Ok(await catalogService.ArchiveAsync(User.GetUserId(), messId, itemId, cancellationToken));

    /// <summary>Brings an archived item back (Manager only).</summary>
    [HttpPost("{itemId:guid}/restore")]
    public async Task<ActionResult<CatalogItemResponse>> Restore(Guid messId, Guid itemId, CancellationToken cancellationToken) =>
        Ok(await catalogService.RestoreAsync(User.GetUserId(), messId, itemId, cancellationToken));
}
