using System.ComponentModel.DataAnnotations;

namespace ShootsNLadders.Api.Dtos;

public sealed record UpdateTimeZoneRequest
{
    [MaxLength(100)]
    public required string TimeZone { get; init; }
}
