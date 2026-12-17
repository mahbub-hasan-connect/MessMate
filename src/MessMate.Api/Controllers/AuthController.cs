using MessMate.Application.Common.Interfaces;
using MessMate.Application.Features.Auth;
using MessMate.Infrastructure.Identity;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace MessMate.Api.Controllers;

/// <summary>Registration and login. Issues the JWT every other endpoint requires.</summary>
/// <param name="userManager">Identity's account manager (create, find, check password, lockout).</param>
/// <param name="jwtTokenGenerator">Issues the bearer token returned to the client.</param>
/// <param name="signUpService">One-step sign-up (account, profile and mess).</param>
[ApiController]
[Route("api/auth")]
public sealed class AuthController(
    UserManager<ApplicationUser> userManager,
    IJwtTokenGenerator jwtTokenGenerator,
    SignUpService signUpService) : ControllerBase
{
    /// <summary>
    /// Signs up in one step: login, profile and a new or joined mess. The response has the
    /// token and the mess id, so the app opens the dashboard straight away.
    /// </summary>
    [HttpPost("signup")]
    public async Task<ActionResult<SignUpResponse>> SignUp(SignUpRequest request, CancellationToken cancellationToken) =>
        Ok(await signUpService.SignUpAsync(request, cancellationToken));

    /// <summary>Creates a new login account (FR-REG-01).</summary>
    [HttpPost("register")]
    public async Task<ActionResult<AuthResponse>> Register(RegisterRequest request)
    {
        var user = new ApplicationUser
        {
            UserName = request.Email,
            Email = request.Email,
            PhoneNumber = request.PhoneNumber,
        };

        var result = await userManager.CreateAsync(user, request.Password);
        if (!result.Succeeded)
        {
            foreach (var error in result.Errors)
            {
                ModelState.AddModelError(error.Code, error.Description);
            }

            return ValidationProblem(ModelState);
        }

        var (token, expiresAtUtc) = jwtTokenGenerator.GenerateToken(user.Id, user.Email!);
        return Ok(new AuthResponse(token, expiresAtUtc));
    }

    /// <summary>Authenticates an existing user and issues a JWT.</summary>
    [HttpPost("login")]
    public async Task<ActionResult<AuthResponse>> Login(LoginRequest request)
    {
        var user = await userManager.FindByEmailAsync(request.Email);
        if (user is null)
        {
            // Deliberately the same message as a wrong password: don't reveal
            // whether the email exists.
            return Unauthorized(new { message = "Invalid email or password." });
        }

        if (await userManager.IsLockedOutAsync(user))
        {
            return Unauthorized(new
            {
                message = "This account is temporarily locked after repeated failed sign-in attempts. Try again later.",
            });
        }

        var passwordValid = await userManager.CheckPasswordAsync(user, request.Password);
        if (!passwordValid)
        {
            await userManager.AccessFailedAsync(user);
            return Unauthorized(new { message = "Invalid email or password." });
        }

        await userManager.ResetAccessFailedCountAsync(user);

        var (token, expiresAtUtc) = jwtTokenGenerator.GenerateToken(user.Id, user.Email!);
        return Ok(new AuthResponse(token, expiresAtUtc));
    }
}
