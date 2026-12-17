using MessMate.Application.Common.Interfaces;

namespace MessMate.Tests.Application.Fakes;

/// <summary>In-memory accounts: emails must be unique and passwords at least 8 characters.</summary>
internal sealed class FakeUserAccountService : IUserAccountService
{
    private readonly Dictionary<Guid, string> _accounts = [];

    public IReadOnlyCollection<string> Emails => _accounts.Values;

    public Task<AccountCreationResult> CreateAsync(string email, string password, CancellationToken cancellationToken = default)
    {
        if (_accounts.ContainsValue(email))
        {
            return Task.FromResult(new AccountCreationResult(false, Guid.Empty, [$"Email '{email}' is already taken."]));
        }

        if (password.Length < 8)
        {
            return Task.FromResult(new AccountCreationResult(false, Guid.Empty, ["Passwords must be at least 8 characters."]));
        }

        var id = Guid.NewGuid();
        _accounts[id] = email;
        return Task.FromResult(new AccountCreationResult(true, id, []));
    }

    public Task DeleteAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        _accounts.Remove(userId);
        return Task.CompletedTask;
    }
}

/// <summary>Issues a readable fake token.</summary>
internal sealed class FakeJwtTokenGenerator : IJwtTokenGenerator
{
    public (string Token, DateTime ExpiresAtUtc) GenerateToken(Guid userId, string email) =>
        ($"token-for-{userId}", DateTime.UtcNow.AddHours(1));
}
