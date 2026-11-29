using Microsoft.AspNetCore.Mvc;
using ShootsNLadders.Api.Dtos;
using ShootsNLadders.Api.Extensions;
using ShootsNLadders.Core.Interfaces;
using ShootsNLadders.Core.Services.Outputs;

namespace ShootsNLadders.Api.Controllers;

[ApiController]
[Route("api/auth")]
public sealed class AuthController(IAuthService authService) : ControllerBase
{
    private const string RefreshCookie = "refresh_token";
    private const string RefreshCookiePath = "/api/auth";

    [HttpPost("register")]
    [ProducesResponseType<AuthResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<AuthResponse>> Register(RegisterRequest request, CancellationToken ct)
    {
        var result = await authService.RegisterAsync(request.ToInput(), ct);
        return result.IsSuccess ? Ok(Issue(result.Value)) : this.Problem(result.Error!);
    }

    [HttpPost("login")]
    [ProducesResponseType<AuthResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<AuthResponse>> Login(LoginRequest request, CancellationToken ct)
    {
        var result = await authService.LoginAsync(request.ToInput(), ct);
        return result.IsSuccess ? Ok(Issue(result.Value)) : this.Problem(result.Error!);
    }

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

    [HttpPost("logout")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Logout(CancellationToken ct)
    {
        await authService.LogoutAsync(Request.Cookies[RefreshCookie] ?? "", ct);
        ClearRefreshCookie();
        return NoContent();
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
