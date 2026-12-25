using MessMate.Application.Common.Interfaces;
using MessMate.Application.Features.Messes;
using MessMate.Application.Features.Profiles;
using MessMate.Domain.Common;

namespace MessMate.Application.Features.Auth;

/// <summary>
/// Sign-up in one step: create the login, save the profile, then create, join or ask to join a mess,
/// so a new person goes straight to their dashboard instead of an empty "your messes" page.
/// </summary>
/// <remarks>
/// Everything that can be checked is checked <b>before</b> the account is created (profile
/// fields, mess name, join code, accepted rules version). If a later step still fails, the new
/// account is deleted again, so a failed sign-up never leaves a half-made account behind.
/// </remarks>
public sealed class SignUpService(
    IUserAccountService accounts,
    IJwtTokenGenerator tokens,
    ProfileService profileService,
    MessService messService,
    JoinRequestService joinRequests)
{
    /// <summary>Signs a new person up and puts them in a mess.</summary>
    /// <exception cref="DomainException">When any input is invalid or the email is taken (→ 400).</exception>
    public async Task<SignUpResponse> SignUpAsync(SignUpRequest request, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        // 1. Validate first, so nothing is created when the form has a mistake.
        ProfileService.Validate(request.Profile);
        switch (request.Mode)
        {
            case SignUpMode.CreateMess:
                MessService.ValidateNewMessName(request.MessName);
                break;
            case SignUpMode.JoinMess:
                await messService.EnsureCanJoinAsync(request.JoinCode ?? string.Empty, request.AcceptedRulesVersion, cancellationToken);
                break;
            case SignUpMode.RequestMess:
                await joinRequests.EnsureCanRequestAsync(ToJoinRequest(request), cancellationToken);
                break;
            default:
                throw new DomainException("Choose whether to create a mess, join one or ask to join.");
        }

        // 2. The login account.
        var account = await accounts.CreateAsync(request.Email, request.Password, cancellationToken);
        if (!account.Succeeded)
        {
            throw new DomainException(string.Join(" ", account.Errors));
        }

        // 3. Profile and mess. Undo the account if either fails.
        try
        {
            await profileService.SubmitAsync(account.UserId, request.Profile, cancellationToken);

            Guid? messId = null; // Stays null for a request: they are not in the mess yet.
            switch (request.Mode)
            {
                case SignUpMode.CreateMess:
                    messId = (await messService.CreateAsync(account.UserId, new CreateMessRequest(request.MessName!), cancellationToken)).MessId;
                    break;
                case SignUpMode.JoinMess:
                    messId = (await messService.JoinAsync(
                        account.UserId, new JoinMessRequest(request.JoinCode!, request.AcceptedRulesVersion), cancellationToken)).MessId;
                    break;
                default:
                    await joinRequests.RequestAsync(account.UserId, ToJoinRequest(request), cancellationToken);
                    break;
            }

            var (token, expiresAtUtc) = tokens.GenerateToken(account.UserId, request.Email);
            return new SignUpResponse(token, expiresAtUtc, messId);
        }
        catch
        {
            await accounts.DeleteAsync(account.UserId, CancellationToken.None);
            throw;
        }
    }
    private static RequestToJoinRequest ToJoinRequest(SignUpRequest request) =>
        new(request.RequestMessId ?? Guid.Empty, request.RequestNote, request.AcceptedRulesVersion);
}
