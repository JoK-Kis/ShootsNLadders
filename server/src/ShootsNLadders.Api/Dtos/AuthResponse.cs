using ShootsNLadders.Core.Services.Outputs;

namespace ShootsNLadders.Api.Dtos;

public sealed record AuthResponse
{
    public required string AccessToken { get; init; }
    public required DateTime AccessTokenExpiresAt { get; init; }

    public static AuthResponse From(AuthTokens tokens) => new()
    {
        AccessToken = tokens.AccessToken,
        AccessTokenExpiresAt = tokens.AccessTokenExpiresAt,
    };
}
