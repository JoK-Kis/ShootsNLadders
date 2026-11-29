using ShootsNLadders.Core.Common;
using ShootsNLadders.Core.Entities;

namespace ShootsNLadders.Core.Errors;

public static class EntryErrors
{
    public static readonly Error AlreadyExists = new(
        "entry.already_exists",
        "An entry for this date already exists.",
        ErrorType.Conflict);

    public static readonly Error FutureDate = new(
        "entry.future_date",
        "Entries can't be created for future dates.",
        ErrorType.Validation);

    public static readonly Error NotFound = new(
        "entry.not_found",
        "No entry exists for this date.",
        ErrorType.NotFound);

    public static readonly Error InvalidRating = new(
        "entry.invalid_rating",
        $"Ratings must be whole numbers from {Entry.MinRating} to {Entry.MaxRating}.",
        ErrorType.Validation);

    public static readonly Error InvalidRange = new(
        "entry.invalid_range",
        "'from' must be on or before 'to'.",
        ErrorType.Validation);
}
