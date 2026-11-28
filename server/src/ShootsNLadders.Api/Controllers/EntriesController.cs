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

        // Location points to the entry's own URL; GET /api/entries/{date} arrives in step 3.
        return Created($"/api/entries/{response.Date:yyyy-MM-dd}", response);
    }

    /// <summary>GET /api/entries: all entries, newest first.</summary>
    [HttpGet]
    [ProducesResponseType<IReadOnlyList<EntryResponse>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<EntryResponse>>> GetAll(CancellationToken ct)
    {
        var entries = await entryService.GetAllAsync(ct);
        return Ok(entries.Select(EntryResponse.From).ToList());
    }
}
