using ShootsNLadders.Core.Common;
using ShootsNLadders.Core.Interfaces;

namespace ShootsNLadders.Core.Tests.Fakes;

public sealed class FakeUserProfileService : IUserProfileService
{
    public TimeZoneInfo TimeZone { get; set; } = TimeZoneInfo.Utc;

    public Task<TimeZoneInfo> GetTimeZoneAsync(Guid userId, CancellationToken ct = default)
        => Task.FromResult(TimeZone);

    public Task<Result> UpdateTimeZoneAsync(Guid userId, string timeZoneId, CancellationToken ct = default)
    {
        TimeZone = TimeZoneInfo.FindSystemTimeZoneById(timeZoneId);
        return Task.FromResult(Result.Success());
    }
}
