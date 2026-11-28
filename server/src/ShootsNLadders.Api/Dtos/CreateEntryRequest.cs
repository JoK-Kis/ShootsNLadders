using System.ComponentModel.DataAnnotations;
using ShootsNLadders.Core.Entities;
using ShootsNLadders.Core.Services.Inputs;

namespace ShootsNLadders.Api.Dtos;

/// <summary>
/// JSON body for POST /api/entries. Validated automatically by [ApiController] before the
/// controller runs: `required` rejects missing fields, the attributes reject out-of-range values.
/// </summary>
public sealed record CreateEntryRequest
{
    public required DateOnly Date { get; init; }

    [Range(Entry.MinRating, Entry.MaxRating)]
    public required int Physical { get; init; }

    [Range(Entry.MinRating, Entry.MaxRating)]
    public required int Mental { get; init; }

    [Range(Entry.MinRating, Entry.MaxRating)]
    public required int Emotional { get; init; }

    [MaxLength(Entry.NoteMaxLength)]
    public string? Note { get; init; }

    /// <summary>Converts the request into the input record Core's EntryService expects.</summary>
    public CreateEntryInput ToInput() => new(Date, Physical, Mental, Emotional, Note);
}
