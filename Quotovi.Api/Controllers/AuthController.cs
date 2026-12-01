using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Quotovi.Api.Auth;
using Quotovi.Api.Contracts;
using Quotovi.Api.Domain;
using Quotovi.Api.Persistence;

namespace Quotovi.Api.Controllers;

[ApiController]
[Route("api/v1/auth")]
public sealed class AuthController(
    IUserRepository users,
    IPasswordHasher<AppUser> passwordHasher,
    JwtTokenService tokens) : ControllerBase
{
    [AllowAnonymous]
    [HttpPost("register")]
    [ProducesResponseType<UserResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<UserResponse>> Register(RegisterRequest request, CancellationToken ct)
    {
        var user = AppUser.CreateRegular(request.Email, DateTimeOffset.UtcNow);
        user.SetPasswordHash(passwordHasher.HashPassword(user, request.Password));

        if (!await users.TryAddAsync(user, ct))
        {
            return Problem(statusCode: StatusCodes.Status409Conflict, title: "Email already registered");
        }

        return CreatedAtAction(nameof(Me), null, UserResponse.From(user));
    }

    [AllowAnonymous]
    [HttpPost("login")]
    [ProducesResponseType<AuthResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<AuthResponse>> Login(LoginRequest request, CancellationToken ct)
    {
        var user = await users.GetByEmailAsync(AppUser.NormalizeEmail(request.Email), ct);
        if (user is null
            || passwordHasher.VerifyHashedPassword(user, user.PasswordHash, request.Password)
                == PasswordVerificationResult.Failed)
        {
            return Problem(statusCode: StatusCodes.Status401Unauthorized, title: "Invalid email or password");
        }

        var (token, expiresAt) = tokens.CreateToken(user, DateTimeOffset.UtcNow);
        return new AuthResponse(token, "Bearer", expiresAt, UserResponse.From(user));
    }

    [HttpGet("me")]
    [ProducesResponseType<UserResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<UserResponse>> Me(CancellationToken ct)
    {
        var user = await users.GetByIdAsync(User.GetUserId(), ct);
        if (user is null)
        {
            return Problem(statusCode: StatusCodes.Status401Unauthorized, title: "User no longer exists");
        }

        return UserResponse.From(user);
    }
}
