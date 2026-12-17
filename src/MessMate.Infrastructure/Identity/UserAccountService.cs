using MessMate.Application.Common.Interfaces;
using Microsoft.AspNetCore.Identity;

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
    public async Task DeleteAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        var user = await userManager.FindByIdAsync(userId.ToString());
        if (user is not null)
        {
            await userManager.DeleteAsync(user);
        }
    }
}
