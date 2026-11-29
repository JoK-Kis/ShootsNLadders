using System.ComponentModel.DataAnnotations;

namespace ShootsNLadders.Api.RateLimiting;

public sealed class RateLimitOptions
{
    public const string SectionName = "RateLimits";

    [Range(1, 10_000)]
    public int Auth { get; init; }

    [Range(1, 10_000)]
    public int Session { get; init; }

    [Range(1, 10_000)]
    public int Write { get; init; }

    [Range(1, 10_000)]
    public int Read { get; init; }

    [Range(1, 10_000)]
    public int Admin { get; init; }
}
