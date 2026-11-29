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
[Route("api/admin/invites")]
[ProducesResponseType(StatusCodes.Status401Unauthorized)]
[ProducesResponseType(StatusCodes.Status403Forbidden)]
public sealed class AdminInvitesController(IInviteService inviteService) : ControllerBase
{
    [HttpPost]
    [ProducesResponseType<CreatedInviteResponse>(StatusCodes.Status201Created)]
    public async Task<ActionResult<CreatedInviteResponse>> Create(CancellationToken ct)
    {
        var invite = await inviteService.CreateAsync(ct);
        return StatusCode(StatusCodes.Status201Created, CreatedInviteResponse.From(invite));
    }

    [HttpGet]
    [ProducesResponseType<IReadOnlyList<InviteResponse>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<InviteResponse>>> List(CancellationToken ct)
    {
        var invites = await inviteService.ListAsync(ct);
        return Ok(invites.Select(InviteResponse.From).ToList());
    }

    [HttpDelete("{id}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Revoke(Guid id, CancellationToken ct)
    {
        var result = await inviteService.RevokeAsync(id, ct);
        return result.IsSuccess ? NoContent() : this.Problem(result.Error!);
    }
}
