namespace MessMate.Application.Common.Interfaces;

/// <summary>The result of trying to create a login account.</summary>
/// <param name="Succeeded">True when the account was created.</param>
/// <param name="UserId">The new user's id (empty when it failed).</param>
/// <param name="Errors">Readable reasons when it failed, e.g. "Email is already taken."</param>
public sealed record AccountCreationResult(bool Succeeded, Guid UserId, IReadOnlyList<string> Errors);

/// <summary>
/// Creates, finds and removes login accounts. Implemented in Infrastructure with ASP.NET Identity,
/// so the sign-up use case can be tested without Identity or a database.
/// </summary>
public interface IUserAccountService
{
    /// <summary>Creates a login account with an email and password.</summary>
    Task<AccountCreationResult> CreateAsync(string email, string password, CancellationToken cancellationToken = default);

    /// <summary>The user with this login email, or null.</summary>
    Task<Guid?> FindIdByEmailAsync(string email, CancellationToken cancellationToken = default);

    /// <summary>Login emails of several users, by user id.</summary>
    Task<IReadOnlyDictionary<Guid, string>> GetEmailsAsync(IReadOnlyCollection<Guid> userIds, CancellationToken cancellationToken = default);

    /// <summary>Deletes an account again (used when a later sign-up step fails).</summary>
    Task DeleteAsync(Guid userId, CancellationToken cancellationToken = default);
}
