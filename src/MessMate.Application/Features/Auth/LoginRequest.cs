using System.ComponentModel.DataAnnotations;

namespace MessMate.Application.Features.Auth;

/// <summary>Request body for signing in to an existing account.</summary>
/// <param name="Email">The account's email address.</param>
/// <param name="Password">The account's password.</param>
public sealed record LoginRequest(
    [Required, EmailAddress] string Email,
    [Required] string Password);
