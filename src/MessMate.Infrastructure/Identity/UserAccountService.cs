using MessMate.Application.Common.Interfaces;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace MessMate.Infrastructure.Identity;

/// <summary>ASP.NET Identity implementation of <see cref="IUserAccountService"/>.</summary>
/// <param name="userManager">Identity's account manager (password rules, unique email, hashing).</param>
internal sealed class UserAccountService(UserManager<ApplicationUser> userManager) : IUserAccountService
{
    /// <inheritdoc />
    public async Task<AccountCreationResult> CreateAsync(string email, string password, CancellationToken cancellationToken = default)
    {
        var user = new ApplicationUser { UserName = email, Email = email };
        var result = await userManager.CreateAsync(user, password);

        return result.Succeeded
            ? new AccountCreationResult(true, user.Id, [])
            : new AccountCreationResult(false, Guid.Empty, result.Errors.Select(e => e.Description).ToList());
    }

    /// <inheritdoc />
    public async Task<Guid?> FindIdByEmailAsync(string email, CancellationToken cancellationToken = default) =>
        (await userManager.FindByEmailAsync(email))?.Id;

    /// <inheritdoc />
    public async Task<IReadOnlyDictionary<Guid, string>> GetEmailsAsync(IReadOnlyCollection<Guid> userIds, CancellationToken cancellationToken = default)
    {
        var ids = userIds.ToArray();
        return await userManager.Users
            .Where(u => ids.Contains(u.Id))
            .ToDictionaryAsync(u => u.Id, u => u.Email ?? string.Empty, cancellationToken);
    }

    /// <inheritdoc />
    public async Task DeleteAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        var user = await userManager.FindByIdAsync(userId.ToString());
        if (user is not null)
        {
            await userManager.DeleteAsync(user);
        }
    }
}
