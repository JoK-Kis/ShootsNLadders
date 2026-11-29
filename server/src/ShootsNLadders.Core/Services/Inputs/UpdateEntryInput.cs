namespace ShootsNLadders.Core.Services.Inputs;

/// <summary>
/// The new values for an existing entry. No date: the date comes from the URL and can't change.
/// </summary>
public sealed record UpdateEntryInput(
    int Physical,
    int Mental,
    int Emotional,
    string? Note);
