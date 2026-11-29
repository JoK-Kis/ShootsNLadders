using System.ComponentModel.DataAnnotations;
using ShootsNLadders.Core.Entities;
using ShootsNLadders.Core.Services.Inputs;

namespace ShootsNLadders.Api.Dtos;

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

    public UpdateEntryInput ToInput() => new(Physical, Mental, Emotional, Note);
}
