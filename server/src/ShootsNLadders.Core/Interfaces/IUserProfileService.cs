using ShootsNLadders.Core.Common;

namespace ShootsNLadders.Core.Interfaces;

public interface IUserProfileService
{
    Task<TimeZoneInfo> GetTimeZoneAsync(Guid userId, CancellationToken ct = default);

    Task<Result> UpdateTimeZoneAsync(Guid userId, string timeZoneId, CancellationToken ct = default);
}
