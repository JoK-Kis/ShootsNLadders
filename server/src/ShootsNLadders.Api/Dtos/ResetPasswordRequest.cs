using System.ComponentModel.DataAnnotations;
using ShootsNLadders.Core.Services.Inputs;

namespace ShootsNLadders.Api.Dtos;

public sealed record ResetPasswordRequest
{
    [MaxLength(256)]
    public required string UserName { get; init; }

    [MaxLength(32)]
    public required string RecoveryCode { get; init; }

    public required string NewPassword { get; init; }

    public ResetPasswordInput ToInput() => new(UserName, RecoveryCode, NewPassword);
}
