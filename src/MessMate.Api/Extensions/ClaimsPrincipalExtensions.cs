using System.Security.Claims;

namespace MessMate.Api.Extensions;

/// <summary>Helpers for reading values out of the signed-in user's validated JWT.</summary>
internal static class ClaimsPrincipalExtensions
{
    /// <summary>
    /// The signed-in user's id. Always taken from the token — never from the URL or body —
    /// so a user cannot act as someone else by changing a parameter (FR-PRIV-03).
    /// </summary>
    /// <exception cref="InvalidOperationException">When the token has no user id claim.</exception>
    public static Guid GetUserId(this ClaimsPrincipal user)
    {
        var value = user.FindFirstValue(ClaimTypes.NameIdentifier)
            ?? throw new InvalidOperationException("The access token is missing the user id claim.");
        return Guid.Parse(value);
    }
}
