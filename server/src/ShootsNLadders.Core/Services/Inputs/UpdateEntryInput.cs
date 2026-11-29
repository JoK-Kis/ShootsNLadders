namespace ShootsNLadders.Core.Services.Inputs;

public sealed record UpdateEntryInput(
    int Physical,
    int Mental,
    int Emotional,
    string? Note);
