using ShootsNLadders.Core.Common;
using ShootsNLadders.Core.Entities;
using ShootsNLadders.Core.Errors;
using ShootsNLadders.Core.Interfaces;
using ShootsNLadders.Core.Services.Inputs;

namespace ShootsNLadders.Core.Services;

public sealed class EntryService(
    IEntryRepository entries,
    IUnitOfWork unitOfWork,
    IUserProfileService profiles,
    TimeProvider time) : IEntryService
{
    public async Task<Result<Entry>> CreateAsync(Guid userId, CreateEntryInput input, CancellationToken ct = default)
    {
        if (!AreValidRatings(input.Physical, input.Mental, input.Emotional))
            return Result<Entry>.Failure(EntryErrors.InvalidRating);

        var now = time.GetUtcNow().UtcDateTime;

        var zone = await profiles.GetTimeZoneAsync(userId, ct);
        var localToday = DateOnly.FromDateTime(TimeZoneInfo.ConvertTimeFromUtc(now, zone));
        if (input.Date > localToday)
            return Result<Entry>.Failure(EntryErrors.FutureDate);

        if (await entries.GetByDateAsync(userId, input.Date, ct) is not null)
            return Result<Entry>.Failure(EntryErrors.AlreadyExists);

        var entry = new Entry
        {
            UserId = userId,
            Date = input.Date,
            Physical = input.Physical,
            Mental = input.Mental,
            Emotional = input.Emotional,
            Note = NormalizeNote(input.Note),
            CreatedAt = now,
        };

        entries.Add(entry);

        try
        {
            await unitOfWork.SaveChangesAsync(ct);
        }
        catch (UniqueConstraintException)
        {
            // Another request saved this day after our check above.
            return Result<Entry>.Failure(EntryErrors.AlreadyExists);
        }

        return Result<Entry>.Success(entry);
    }

    public async Task<Result<IReadOnlyList<Entry>>> GetRangeAsync(Guid userId, DateOnly? from, DateOnly? to, CancellationToken ct = default)
    {
        if (from > to)
            return Result<IReadOnlyList<Entry>>.Failure(EntryErrors.InvalidRange);

        var list = await entries.GetRangeAsync(userId, from, to, ct);
        return Result<IReadOnlyList<Entry>>.Success(list);
    }

    public async Task<Result<Entry>> GetByDateAsync(Guid userId, DateOnly date, CancellationToken ct = default)
    {
        var entry = await entries.GetByDateAsync(userId, date, ct);
        return entry is null
            ? Result<Entry>.Failure(EntryErrors.NotFound)
            : Result<Entry>.Success(entry);
    }

    public async Task<Result<Entry>> UpdateAsync(Guid userId, DateOnly date, UpdateEntryInput input, CancellationToken ct = default)
    {
        if (!AreValidRatings(input.Physical, input.Mental, input.Emotional))
            return Result<Entry>.Failure(EntryErrors.InvalidRating);

        var entry = await entries.GetByDateAsync(userId, date, ct);
        if (entry is null)
            return Result<Entry>.Failure(EntryErrors.NotFound);

        entry.Physical = input.Physical;
        entry.Mental = input.Mental;
        entry.Emotional = input.Emotional;
        entry.Note = NormalizeNote(input.Note);

        await unitOfWork.SaveChangesAsync(ct);
        return Result<Entry>.Success(entry);
    }

    public async Task<Result> DeleteAsync(Guid userId, DateOnly date, CancellationToken ct = default)
    {
        var entry = await entries.GetByDateAsync(userId, date, ct);
        if (entry is null)
            return Result.Failure(EntryErrors.NotFound);

        entries.Remove(entry);
        await unitOfWork.SaveChangesAsync(ct);
        return Result.Success();
    }

    private static bool AreValidRatings(params int[] ratings)
        => ratings.All(r => r is >= Entry.MinRating and <= Entry.MaxRating);

    private static string? NormalizeNote(string? note)
        => string.IsNullOrWhiteSpace(note) ? null : note.Trim();
}
