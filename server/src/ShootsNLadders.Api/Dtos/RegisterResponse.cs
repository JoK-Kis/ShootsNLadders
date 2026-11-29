using ShootsNLadders.Core.Services.Outputs;

namespace ShootsNLadders.Api.Dtos;

public sealed record RegisterResponse
{
    public required string AccessToken { get; init; }
    public required DateTime AccessTokenExpiresAt { get; init; }
    public required IReadOnlyList<string> RecoveryCodes { get; init; }

    public static RegisterResponse From(Registration registration) => new()
    {
        AccessToken = registration.Tokens.AccessToken,
        AccessTokenExpiresAt = registration.Tokens.AccessTokenExpiresAt,
        RecoveryCodes = registration.RecoveryCodes,
    };
}
