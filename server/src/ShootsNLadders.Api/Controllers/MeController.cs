using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using ShootsNLadders.Api.Dtos;
using ShootsNLadders.Api.Extensions;
using ShootsNLadders.Api.RateLimiting;
using ShootsNLadders.Core.Interfaces;

namespace ShootsNLadders.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/me")]
[ProducesResponseType(StatusCodes.Status401Unauthorized)]
public sealed class MeController(IUserProfileService profiles) : ControllerBase
{
    [EnableRateLimiting(RateLimitGroups.Write)]
    [HttpPut("time-zone")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> UpdateTimeZone(UpdateTimeZoneRequest request, CancellationToken ct)
    {
        var result = await profiles.UpdateTimeZoneAsync(User.GetUserId(), request.TimeZone, ct);
        return result.IsSuccess ? NoContent() : this.Problem(result.Error!);
    }
}
