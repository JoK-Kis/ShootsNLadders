using System.Globalization;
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
[Route("api/entries")]
[ProducesResponseType(StatusCodes.Status401Unauthorized)]
public sealed class EntriesController(IEntryService entryService) : ControllerBase
{
    [EnableRateLimiting(RateLimitGroups.Write)]
    [HttpPost]
    [ProducesResponseType<EntryResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<EntryResponse>> Create(CreateEntryRequest request, CancellationToken ct)
    {
        var result = await entryService.CreateAsync(User.GetUserId(), request.ToInput(), ct);
        if (!result.IsSuccess)
            return this.Problem(result.Error!);

        var response = EntryResponse.From(result.Value);

        // String, not DateOnly: a DateOnly route value is formatted as 11/28/2026.
        return CreatedAtAction(nameof(GetByDate), new { date = response.Date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) }, response);
    }

    [EnableRateLimiting(RateLimitGroups.Read)]
    [HttpGet]
    [ProducesResponseType<IReadOnlyList<EntryResponse>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<IReadOnlyList<EntryResponse>>> GetRange(
        [FromQuery] DateOnly? from, [FromQuery] DateOnly? to, CancellationToken ct)
    {
        var result = await entryService.GetRangeAsync(User.GetUserId(), from, to, ct);
        return result.IsSuccess
            ? Ok(result.Value.Select(EntryResponse.From).ToList())
            : this.Problem(result.Error!);
    }

    [EnableRateLimiting(RateLimitGroups.Read)]
    [HttpGet("{date}")]
    [ProducesResponseType<EntryResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<EntryResponse>> GetByDate(DateOnly date, CancellationToken ct)
    {
        var result = await entryService.GetByDateAsync(User.GetUserId(), date, ct);
        return result.IsSuccess ? Ok(EntryResponse.From(result.Value)) : this.Problem(result.Error!);
    }

    [EnableRateLimiting(RateLimitGroups.Write)]
    [HttpPut("{date}")]
    [ProducesResponseType<EntryResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<EntryResponse>> Update(DateOnly date, UpdateEntryRequest request, CancellationToken ct)
    {
        var result = await entryService.UpdateAsync(User.GetUserId(), date, request.ToInput(), ct);
        return result.IsSuccess ? Ok(EntryResponse.From(result.Value)) : this.Problem(result.Error!);
    }

    [EnableRateLimiting(RateLimitGroups.Write)]
    [HttpDelete("{date}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Delete(DateOnly date, CancellationToken ct)
    {
        var result = await entryService.DeleteAsync(User.GetUserId(), date, ct);
        return result.IsSuccess ? NoContent() : this.Problem(result.Error!);
    }
}
