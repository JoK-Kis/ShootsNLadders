using Microsoft.AspNetCore.Mvc;
using ShootsNLadders.Api.Dtos;
using ShootsNLadders.Api.Extensions;
using ShootsNLadders.Core.Interfaces;

namespace ShootsNLadders.Api.Controllers;

/// <summary>
/// HTTP endpoints for daily entries. Translates between HTTP/JSON and Core; no business rules here.
/// </summary>
[ApiController]
[Route("api/entries")]
public sealed class EntriesController(IEntryService entryService) : ControllerBase
{
    /// <summary>POST /api/entries: log one day.</summary>
    [HttpPost]
    [ProducesResponseType<EntryResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<EntryResponse>> Create(CreateEntryRequest request, CancellationToken ct)
    {
        var result = await entryService.CreateAsync(request.ToInput(), ct);
        if (!result.IsSuccess)
            return this.Problem(result.Error!);

        var response = EntryResponse.From(result.Value);

        // Location header = the URL of GetByDate, built by routing. The date is passed as a string:
        // a DateOnly would be formatted as "11/28/2026" and end up as /api/entries/11%2F28%2F2026.
        return CreatedAtAction(nameof(GetByDate), new { date = response.Date.ToString("yyyy-MM-dd") }, response);
    }

    /// <summary>GET /api/entries: all entries, newest first.</summary>
    [HttpGet]
    [ProducesResponseType<IReadOnlyList<EntryResponse>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<EntryResponse>>> GetAll(CancellationToken ct)
    {
        var entries = await entryService.GetAllAsync(ct);
        return Ok(entries.Select(EntryResponse.From).ToList());
    }

    /// <summary>GET /api/entries/{date}: one day, e.g. /api/entries/2026-11-28.</summary>
    [HttpGet("{date}")]
    [ProducesResponseType<EntryResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<EntryResponse>> GetByDate(DateOnly date, CancellationToken ct)
    {
        var result = await entryService.GetByDateAsync(date, ct);
        return result.IsSuccess ? Ok(EntryResponse.From(result.Value)) : this.Problem(result.Error!);
    }

    /// <summary>PUT /api/entries/{date}: replace an existing day's ratings and note. Never creates.</summary>
    [HttpPut("{date}")]
    [ProducesResponseType<EntryResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<EntryResponse>> Update(DateOnly date, UpdateEntryRequest request, CancellationToken ct)
    {
        var result = await entryService.UpdateAsync(date, request.ToInput(), ct);
        return result.IsSuccess ? Ok(EntryResponse.From(result.Value)) : this.Problem(result.Error!);
    }

    /// <summary>DELETE /api/entries/{date}: permanently delete a day.</summary>
    [HttpDelete("{date}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Delete(DateOnly date, CancellationToken ct)
    {
        var result = await entryService.DeleteAsync(date, ct);
        return result.IsSuccess ? NoContent() : this.Problem(result.Error!);
    }
}
