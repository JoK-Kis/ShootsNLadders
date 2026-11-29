namespace ShootsNLadders.Core.Services.Inputs;

public sealed record CreateEntryInput(
    DateOnly Date,
    int Physical,
    int Mental,
    int Emotional,
    string? Note);
