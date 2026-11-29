using System.ComponentModel.DataAnnotations;
using ShootsNLadders.Core.Entities;
using ShootsNLadders.Core.Services.Inputs;

namespace ShootsNLadders.Api.Dtos;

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

    public CreateEntryInput ToInput() => new(Date, Physical, Mental, Emotional, Note);
}
