using System.ComponentModel.DataAnnotations;

namespace ShootsNLadders.Infrastructure.Identity;

public sealed class JwtOptions
{
    public const string SectionName = "Jwt";

    [Required]
    public string Issuer { get; init; } = "";

    [Required]
    public string Audience { get; init; } = "";

    [Required, MinLength(32)]
    public string SigningKey { get; init; } = "";

    [Range(1, 60)]
    public int AccessTokenMinutes { get; init; }

    [Range(1, 365)]
    public int RefreshTokenDays { get; init; }
}
