namespace ShootsNLadders.Api.Dtos;

public sealed record RecoveryCodesResponse
{
    public required IReadOnlyList<string> RecoveryCodes { get; init; }
}
