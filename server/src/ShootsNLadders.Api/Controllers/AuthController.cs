using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using ShootsNLadders.Api.Dtos;
using ShootsNLadders.Api.Extensions;
using ShootsNLadders.Api.RateLimiting;
using ShootsNLadders.Core.Interfaces;
using ShootsNLadders.Core.Services.Outputs;

namespace ShootsNLadders.Api.Controllers;

[ApiController]
[Route("api/auth")]
public sealed class AuthController(IAuthService authService) : ControllerBase
{
    private const string RefreshCookie = "refresh_token";
    private const string RefreshCookiePath = "/api/auth";

    [EnableRateLimiting(RateLimitGroups.Auth)]
    [HttpPost("register")]
    [ProducesResponseType<RegisterResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<RegisterResponse>> Register(RegisterRequest request, CancellationToken ct)
    {
        var result = await authService.RegisterAsync(request.ToInput(), ct);
        if (!result.IsSuccess)
            return this.Problem(result.Error!);

        Issue(result.Value.Tokens);
        return Ok(RegisterResponse.From(result.Value));
    }

    [EnableRateLimiting(RateLimitGroups.Auth)]
    [HttpPost("login")]
    [ProducesResponseType<AuthResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<AuthResponse>> Login(LoginRequest request, CancellationToken ct)
    {
        var result = await authService.LoginAsync(request.ToInput(), ct);
        return result.IsSuccess ? Ok(Issue(result.Value)) : this.Problem(result.Error!);
    }

    [EnableRateLimiting(RateLimitGroups.Session)]
    [HttpPost("refresh")]
    [ProducesResponseType<AuthResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<AuthResponse>> Refresh(CancellationToken ct)
    {
        var result = await authService.RefreshAsync(Request.Cookies[RefreshCookie] ?? "", ct);
        if (!result.IsSuccess)
        {
            ClearRefreshCookie();
            return this.Problem(result.Error!);
        }

        return Ok(Issue(result.Value));
    }

    [EnableRateLimiting(RateLimitGroups.Session)]
    [HttpPost("logout")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Logout(CancellationToken ct)
    {
        await authService.LogoutAsync(Request.Cookies[RefreshCookie] ?? "", ct);
        ClearRefreshCookie();
        return NoContent();
    }

    [EnableRateLimiting(RateLimitGroups.Auth)]
    [HttpPost("reset-password")]
    [ProducesResponseType<AuthResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<AuthResponse>> ResetPassword(ResetPasswordRequest request, CancellationToken ct)
    {
        var result = await authService.ResetPasswordAsync(request.ToInput(), ct);
        return result.IsSuccess ? Ok(Issue(result.Value)) : this.Problem(result.Error!);
    }

    [Authorize]
    [EnableRateLimiting(RateLimitGroups.Write)]
    [HttpPost("recovery-codes")]
    [ProducesResponseType<RecoveryCodesResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<RecoveryCodesResponse>> RegenerateRecoveryCodes(
        RegenerateRecoveryCodesRequest request, CancellationToken ct)
    {
        var result = await authService.RegenerateRecoveryCodesAsync(User.GetUserId(), request.Password, ct);
        return result.IsSuccess
            ? Ok(new RecoveryCodesResponse { RecoveryCodes = result.Value })
            : this.Problem(result.Error!);
    }

    private AuthResponse Issue(AuthTokens tokens)
    {
        var expires = new DateTimeOffset(tokens.RefreshTokenExpiresAt, TimeSpan.Zero);
        Response.Cookies.Append(RefreshCookie, tokens.RefreshToken, RefreshCookieOptions(expires));
        return AuthResponse.From(tokens);
    }

    private void ClearRefreshCookie()
        => Response.Cookies.Delete(RefreshCookie, RefreshCookieOptions(expires: null));

    private static CookieOptions RefreshCookieOptions(DateTimeOffset? expires) => new()
    {
        HttpOnly = true,
        Secure = true,
        SameSite = SameSiteMode.Strict,
        Path = RefreshCookiePath,
        Expires = expires,
        IsEssential = true,
    };
}
