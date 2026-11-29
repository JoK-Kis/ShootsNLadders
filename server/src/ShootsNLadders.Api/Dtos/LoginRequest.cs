using System.ComponentModel.DataAnnotations;
using ShootsNLadders.Core.Services.Inputs;

namespace ShootsNLadders.Api.Dtos;

public sealed record LoginRequest
{
    [MaxLength(256)]
    public required string UserName { get; init; }

    public required string Password { get; init; }

    public LoginInput ToInput() => new(UserName, Password);
}
