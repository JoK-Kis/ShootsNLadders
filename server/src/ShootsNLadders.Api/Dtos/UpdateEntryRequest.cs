using System.ComponentModel.DataAnnotations;
using ShootsNLadders.Core.Entities;
using ShootsNLadders.Core.Services.Inputs;

namespace ShootsNLadders.Api.Dtos;

/// <summary>
/// JSON body for PUT /api/entries/{date}. Replaces all fields of an existing entry.
/// No date: the URL identifies the entry and the date can't change.
/// </summary>
public sealed record UpdateEntryRequest
{
    [Range(Entry.MinRating, Entry.MaxRating)]
    public required int Physical { get; init; }

    [Range(Entry.MinRating, Entry.MaxRating)]
    public required int Mental { get; init; }

    [Range(Entry.MinRating, Entry.MaxRating)]
    public required int Emotional { get; init; }

    [MaxLength(Entry.NoteMaxLength)]
    public string? Note { get; init; }

    /// <summary>Converts the request into the input record Core's EntryService expects.</summary>
    public UpdateEntryInput ToInput() => new(Physical, Mental, Emotional, Note);
}
