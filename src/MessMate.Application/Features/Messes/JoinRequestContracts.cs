using System.ComponentModel.DataAnnotations;
using MessMate.Application.Features.Profiles;
using MessMate.Domain.Entities;

namespace MessMate.Application.Features.Messes;

/// <summary>Look for messes by their Manager.</summary>
/// <param name="Contact">The Manager's exact phone number or login email.</param>
public sealed record FindByManagerRequest([Required] string Contact);

/// <summary>Ask the Manager of a mess to be let in.</summary>
/// <param name="MessId">The mess, from the search by Manager.</param>
/// <param name="Note">Optional message to the Manager.</param>
/// <param name="AcceptedRulesVersion">The rules version the person read and accepted.</param>
public sealed record RequestToJoinRequest(Guid MessId, string? Note, int? AcceptedRulesVersion);

/// <summary>Switches join requests on or off for a mess.</summary>
/// <param name="Allow">False: people can join only with the link or the code.</param>
public sealed record AllowJoinRequestsRequest(bool Allow);

/// <summary>A request waiting for the Manager, with the person's full details (Manager only).</summary>
public sealed record JoinRequestResponse(
    Guid RequestId,
    DateTime RequestedAtUtc,
    string? Note,
    string Email,
    ProfileResponse Profile);

/// <summary>The caller's own latest request: still waiting, or turned down.</summary>
public sealed record MyJoinRequestResponse(
    Guid RequestId,
    string MessName,
    string ManagerName,
    JoinRequestStatus Status,
    DateTime RequestedAtUtc);
