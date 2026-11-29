using ShootsNLadders.Core.Common;
using ShootsNLadders.Core.Entities;
using ShootsNLadders.Core.Errors;
using ShootsNLadders.Core.Interfaces;
using ShootsNLadders.Core.Services.Inputs;

namespace ShootsNLadders.Core.Services;

/// <summary>
/// Business rules for entries: no future dates, one entry per day.
/// Rating ranges and note length are already checked by the API's DTO validation and the database.
/// </summary>
public sealed class EntryService(
    IEntryRepository entries,
    IUnitOfWork unitOfWork,
    TimeProvider time) : IEntryService
{
    public async Task<Result<Entry>> CreateAsync(CreateEntryInput input, CancellationToken ct = default)
    {
        var now = time.GetUtcNow().UtcDateTime;

        // One-day margin so users in time zones ahead of UTC can log their own "today" (see redflags.md).
        var latestAllowedDate = DateOnly.FromDateTime(now).AddDays(1);
        if (input.Date > latestAllowedDate)
            return Result<Entry>.Failure(EntryErrors.FutureDate);

        if (await entries.GetByDateAsync(input.Date, ct) is not null)
            return Result<Entry>.Failure(EntryErrors.AlreadyExists);

        var entry = new Entry
        {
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
            // Another request saved this day between our check above and this save.
            return Result<Entry>.Failure(EntryErrors.AlreadyExists);
        }

        return Result<Entry>.Success(entry);
    }

    public Task<IReadOnlyList<Entry>> GetAllAsync(CancellationToken ct = default)
        => entries.GetAllAsync(ct);

    public async Task<Result<Entry>> GetByDateAsync(DateOnly date, CancellationToken ct = default)
    {
        var entry = await entries.GetByDateAsync(date, ct);
        return entry is null
            ? Result<Entry>.Failure(EntryErrors.NotFound)
            : Result<Entry>.Success(entry);
    }

    public async Task<Result<Entry>> UpdateAsync(DateOnly date, UpdateEntryInput input, CancellationToken ct = default)
    {
        // Tracked, so EF notices the changes below and writes only the changed columns.
        var entry = await entries.GetByDateAsync(date, ct);
        if (entry is null)
            return Result<Entry>.Failure(EntryErrors.NotFound);

        // No future-date check (the date can't change) and no unique-constraint catch (Date isn't touched).
        entry.Physical = input.Physical;
        entry.Mental = input.Mental;
        entry.Emotional = input.Emotional;
        entry.Note = NormalizeNote(input.Note);

        await unitOfWork.SaveChangesAsync(ct);
        return Result<Entry>.Success(entry);
    }

    public async Task<Result> DeleteAsync(DateOnly date, CancellationToken ct = default)
    {
        var entry = await entries.GetByDateAsync(date, ct);
        if (entry is null)
            return Result.Failure(EntryErrors.NotFound);

        entries.Remove(entry);
        await unitOfWork.SaveChangesAsync(ct);
        return Result.Success();
    }

    /// <summary>Trims the note; empty or whitespace-only notes become null.</summary>
    private static string? NormalizeNote(string? note)
        => string.IsNullOrWhiteSpace(note) ? null : note.Trim();
}
