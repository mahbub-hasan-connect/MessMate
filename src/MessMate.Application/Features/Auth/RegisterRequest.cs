using System.ComponentModel.DataAnnotations;

namespace MessMate.Application.Features.Auth;

/// <summary>Request body for creating a new login account (FR-REG-01).</summary>
/// <param name="Email">The email address used to sign in. Must be unique.</param>
/// <param name="Password">
/// The chosen password. Must meet the complexity rules configured for Identity
/// (see <c>AddInfrastructure</c>) — the account will reject it with a clear
/// per-rule message if it does not.
/// </param>
/// <param name="PhoneNumber">An optional phone number; can also be set later via the profile.</param>
public sealed record RegisterRequest(
    [property: Required, EmailAddress] string Email,
    [property: Required, MinLength(8)] string Password,
    string? PhoneNumber);
