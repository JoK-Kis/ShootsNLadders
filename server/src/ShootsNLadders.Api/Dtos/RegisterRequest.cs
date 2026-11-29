using System.ComponentModel.DataAnnotations;
using ShootsNLadders.Core.Services.Inputs;

namespace ShootsNLadders.Api.Dtos;

public sealed record RegisterRequest
{
    [MaxLength(256)]
    public required string UserName { get; init; }

    public required string Password { get; init; }

    [MaxLength(32)]
    public required string InviteCode { get; init; }

    [MaxLength(100)]
    public required string TimeZone { get; init; }

    public RegisterInput ToInput() => new(UserName, Password, InviteCode, TimeZone);
}
