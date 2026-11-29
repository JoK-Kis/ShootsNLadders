using ShootsNLadders.Core.Entities;

namespace ShootsNLadders.Api.Dtos;

public sealed record EntryResponse
{
    public required DateOnly Date { get; init; }
    public required int Physical { get; init; }
    public required int Mental { get; init; }
    public required int Emotional { get; init; }
    public string? Note { get; init; }
    public required int Total { get; init; }

    public static EntryResponse From(Entry entry) => new()
    {
        Date = entry.Date,
        Physical = entry.Physical,
        Mental = entry.Mental,
        Emotional = entry.Emotional,
        Note = entry.Note,
        Total = entry.Total,
    };
}
