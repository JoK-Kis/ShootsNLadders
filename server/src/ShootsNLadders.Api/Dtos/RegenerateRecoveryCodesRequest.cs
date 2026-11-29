namespace ShootsNLadders.Api.Dtos;

public sealed record RegenerateRecoveryCodesRequest
{
    public required string Password { get; init; }
}
