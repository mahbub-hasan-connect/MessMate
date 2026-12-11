namespace MessMate.Application.Features.Auth;

/// <summary>The issued JWT and when it expires, returned after a successful register or login.</summary>
/// <param name="Token">
/// The bearer token. Send it on every later request as
/// <c>Authorization: Bearer &lt;token&gt;</c>.
/// </param>
/// <param name="ExpiresAtUtc">The UTC instant the token stops being valid.</param>
public sealed record AuthResponse(string Token, DateTime ExpiresAtUtc);
