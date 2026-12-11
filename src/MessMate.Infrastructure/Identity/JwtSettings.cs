namespace MessMate.Infrastructure.Identity;

/// <summary>
/// Configuration for issuing and validating JWTs, bound from the "Jwt"
/// configuration section. <see cref="Key"/> must come from User Secrets (or a
/// real secret store in production) — never from appsettings.json, since that
/// file is committed to source control.
/// </summary>
public sealed class JwtSettings
{
    /// <summary>Name of the configuration section this binds from.</summary>
    public const string SectionName = "Jwt";

    /// <summary>Who issued the token; checked against incoming tokens on every request.</summary>
    public string Issuer { get; init; } = string.Empty;

    /// <summary>Who the token is intended for; checked against incoming tokens on every request.</summary>
    public string Audience { get; init; } = string.Empty;

    /// <summary>
    /// Symmetric signing key (HMAC-SHA256). Must be a long, random string —
    /// at least 32 characters — kept out of source control.
    /// </summary>
    public string Key { get; init; } = string.Empty;

    /// <summary>How long an issued token stays valid.</summary>
    public int ExpiryMinutes { get; init; } = 60;
}
