using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using ShootsNLadders.Api.RateLimiting;
using ShootsNLadders.Api.Dtos;
using ShootsNLadders.Api.Extensions;
using ShootsNLadders.Core.Interfaces;
using ShootsNLadders.Infrastructure.Identity;

namespace ShootsNLadders.Api.Controllers;

[ApiController]
[Authorize(Roles = Roles.Admin)]
[EnableRateLimiting(RateLimitGroups.Admin)]
[Route("api/admin/users")]
[ProducesResponseType(StatusCodes.Status401Unauthorized)]
[ProducesResponseType(StatusCodes.Status403Forbidden)]
public sealed class AdminUsersController(IAuthService authService) : ControllerBase
{
    [HttpPost("{userName}/reset-code")]
    [ProducesResponseType<ResetCodeResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ResetCodeResponse>> IssueResetCode(string userName, CancellationToken ct)
    {
        var result = await authService.IssueResetCodeAsync(userName, ct);
        return result.IsSuccess ? Ok(ResetCodeResponse.From(result.Value)) : this.Problem(result.Error!);
    }
}
