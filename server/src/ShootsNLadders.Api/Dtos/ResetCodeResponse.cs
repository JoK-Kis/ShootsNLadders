using ShootsNLadders.Core.Services.Outputs;

namespace ShootsNLadders.Api.Dtos;

public sealed record ResetCodeResponse
{
    public required string Code { get; init; }
    public required DateTime ExpiresAt { get; init; }

    public static ResetCodeResponse From(IssuedResetCode code) => new()
    {
        Code = code.Code,
        ExpiresAt = code.ExpiresAt,
    };
}
