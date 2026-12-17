using System.ComponentModel.DataAnnotations;
using MessMate.Application.Features.Profiles;

namespace MessMate.Application.Features.Auth;

/// <summary>What a new person wants to do while signing up.</summary>
public enum SignUpMode
{
    /// <summary>Start a new mess and become its Manager.</summary>
    CreateMess = 0,

    /// <summary>Join an existing mess with its join code.</summary>
    JoinMess = 1
}

/// <summary>
/// Everything a new person fills in on the registration page: the login, their profile and
/// either a new mess name or a join code. One request, so they land straight in their dashboard.
/// </summary>
/// <param name="Email">Login email (unique).</param>
/// <param name="Password">Password (8+ characters with upper case, lower case and a digit).</param>
/// <param name="Profile">Personal details the Manager can see.</param>
/// <param name="Mode">Create a mess or join one.</param>
/// <param name="MessName">Name of the new mess (when creating).</param>
/// <param name="JoinCode">The mess's join code (when joining).</param>
/// <param name="AcceptedRulesVersion">The rules version the person agreed to (when joining).</param>
public sealed record SignUpRequest(
    [Required, EmailAddress] string Email,
    [Required, MinLength(8)] string Password,
    [Required] SubmitProfileRequest Profile,
    SignUpMode Mode,
    string? MessName,
    string? JoinCode,
    int? AcceptedRulesVersion);

/// <summary>The issued login token and the mess the new person is now in.</summary>
/// <param name="Token">The bearer token.</param>
/// <param name="ExpiresAtUtc">When the token stops being valid.</param>
/// <param name="MessId">The created or joined mess, so the app can open its dashboard.</param>
public sealed record SignUpResponse(string Token, DateTime ExpiresAtUtc, Guid MessId);
