using Microsoft.AspNetCore.Identity;

namespace MessMate.Infrastructure.Identity;

/// <summary>
/// The Identity user record ASP.NET Core Identity manages directly — login
/// email, hashed password, security stamp, lockout state. Deliberately separate
/// from Domain's <c>MessMember</c>/<c>MemberProfile</c>: "how someone logs in"
/// is an Infrastructure detail, not part of the business model, so the Domain
/// layer never references this type. The two sides are linked only by a plain
/// <see cref="Guid"/> (this user's <see cref="IdentityUser{TKey}.Id"/>, stored
/// as <c>UserId</c> on the Domain entities).
/// </summary>
public sealed class ApplicationUser : IdentityUser<Guid>
{
}
