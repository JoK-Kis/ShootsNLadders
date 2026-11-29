using Microsoft.EntityFrameworkCore;
using ShootsNLadders.Core.Common;
using ShootsNLadders.Core.Errors;
using ShootsNLadders.Core.Interfaces;
using ShootsNLadders.Infrastructure.Data;

namespace ShootsNLadders.Infrastructure.Identity;

public sealed class UserProfileService(AppDbContext db) : IUserProfileService
{
    public async Task<TimeZoneInfo> GetTimeZoneAsync(Guid userId, CancellationToken ct = default)
    {
        var id = await db.Users.Where(u => u.Id == userId).Select(u => u.TimeZoneId).FirstOrDefaultAsync(ct);
        return id is not null && TimeZoneInfo.TryFindSystemTimeZoneById(id, out var zone) ? zone : TimeZoneInfo.Utc;
    }

    public async Task<Result> UpdateTimeZoneAsync(Guid userId, string timeZoneId, CancellationToken ct = default)
    {
        if (!TimeZoneInfo.TryFindSystemTimeZoneById(timeZoneId, out _))
            return Result.Failure(UserErrors.InvalidTimeZone);

        await db.Users.Where(u => u.Id == userId)
            .ExecuteUpdateAsync(set => set.SetProperty(u => u.TimeZoneId, timeZoneId), ct);
        return Result.Success();
    }
}
