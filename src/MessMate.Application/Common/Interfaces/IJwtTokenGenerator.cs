namespace MessMate.Application.Common.Interfaces;

/// <summary>
/// Issues signed JWTs for authenticated users. Implemented in Infrastructure
/// (the actual signing key and algorithm are an Infrastructure detail);
/// Application and Api code depend only on this interface.
/// </summary>
public interface IJwtTokenGenerator
{
    /// <summary>Creates a signed JWT for the given user.</summary>
    /// <param name="userId">The user's unique id (becomes the token's subject claim).</param>
    /// <param name="email">The user's email, included as a claim.</param>
    /// <returns>The encoded token string and the UTC instant it stops being valid.</returns>
    (string Token, DateTime ExpiresAtUtc) GenerateToken(Guid userId, string email);
}
