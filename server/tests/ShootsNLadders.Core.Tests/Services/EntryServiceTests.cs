using Microsoft.Extensions.Time.Testing;
using ShootsNLadders.Core.Entities;
using ShootsNLadders.Core.Errors;
using ShootsNLadders.Core.Services;
using ShootsNLadders.Core.Services.Inputs;
using ShootsNLadders.Core.Tests.Fakes;

namespace ShootsNLadders.Core.Tests.Services;

public sealed class EntryServiceTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 9, 12, 0, 0, TimeSpan.Zero);
    private static readonly DateOnly Today = new(2026, 12, 9);

    private readonly Guid _userId = Guid.NewGuid();
    private readonly Guid _otherUserId = Guid.NewGuid();
    private readonly FakeEntryRepository _entries = new();
    private readonly FakeUnitOfWork _unitOfWork = new();
    private readonly FakeUserProfileService _profiles = new();
    private readonly FakeTimeProvider _time = new(Now);
    private readonly EntryService _service;

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    public EntryServiceTests()
    {
        _service = new EntryService(_entries, _unitOfWork, _profiles, _time);
    }

    [Fact]
    public async Task Create_ValidInput_StoresEntryForUser()
    {
        var result = await _service.CreateAsync(_userId, new CreateEntryInput(Today, 7, 5, 6, null), Ct);

        Assert.True(result.IsSuccess);
        var entry = Assert.Single(_entries.Entries);
        Assert.Same(entry, result.Value);
        Assert.Equal(_userId, entry.UserId);
        Assert.Equal(Today, entry.Date);
        Assert.Equal((7, 5, 6), (entry.Physical, entry.Mental, entry.Emotional));
        Assert.Equal(18, entry.Total);
        Assert.Equal(Now.UtcDateTime, entry.CreatedAt);
        Assert.Equal(1, _unitOfWork.SaveCount);
    }

    [Theory]
    [InlineData(0, 5, 5)]
    [InlineData(11, 5, 5)]
    [InlineData(5, 0, 5)]
    [InlineData(5, 11, 5)]
    [InlineData(5, 5, 0)]
    [InlineData(5, 5, 11)]
    public async Task Create_RatingOutOfRange_ReturnsInvalidRating(int physical, int mental, int emotional)
    {
        var result = await _service.CreateAsync(_userId, new CreateEntryInput(Today, physical, mental, emotional, null), Ct);

        Assert.Equal(EntryErrors.InvalidRating, result.Error);
        Assert.Empty(_entries.Entries);
        Assert.Equal(0, _unitOfWork.SaveCount);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(10)]
    public async Task Create_RatingAtLimit_Succeeds(int rating)
    {
        var result = await _service.CreateAsync(_userId, new CreateEntryInput(Today, rating, rating, rating, null), Ct);

        Assert.True(result.IsSuccess);
    }

    [Fact]
    public async Task Create_FutureDate_ReturnsFutureDate()
    {
        var result = await _service.CreateAsync(_userId, new CreateEntryInput(Today.AddDays(1), 5, 5, 5, null), Ct);

        Assert.Equal(EntryErrors.FutureDate, result.Error);
        Assert.Empty(_entries.Entries);
    }

    [Theory]
    [InlineData("Pacific/Kiritimati", true)]
    [InlineData("UTC", false)]
    [InlineData("Pacific/Pago_Pago", false)]
    public async Task Create_NextUtcDay_DependsOnUserTimeZone(string timeZoneId, bool expectedSuccess)
    {
        _time.SetUtcNow(new DateTimeOffset(2026, 12, 9, 23, 30, 0, TimeSpan.Zero));
        _profiles.TimeZone = TimeZoneInfo.FindSystemTimeZoneById(timeZoneId);

        var result = await _service.CreateAsync(_userId, new CreateEntryInput(new DateOnly(2026, 12, 10), 5, 5, 5, null), Ct);

        Assert.Equal(expectedSuccess, result.IsSuccess);
    }

    [Fact]
    public async Task Create_TodayInUserTimeZoneBehindUtc_Succeeds()
    {
        _time.SetUtcNow(new DateTimeOffset(2026, 12, 10, 5, 0, 0, TimeSpan.Zero));
        _profiles.TimeZone = TimeZoneInfo.FindSystemTimeZoneById("Pacific/Pago_Pago");

        var result = await _service.CreateAsync(_userId, new CreateEntryInput(new DateOnly(2026, 12, 9), 5, 5, 5, null), Ct);

        Assert.True(result.IsSuccess);
    }

    [Fact]
    public async Task Create_DayAlreadyExists_ReturnsAlreadyExists()
    {
        _entries.Entries.Add(NewEntry(_userId, Today));

        var result = await _service.CreateAsync(_userId, new CreateEntryInput(Today, 5, 5, 5, null), Ct);

        Assert.Equal(EntryErrors.AlreadyExists, result.Error);
        Assert.Single(_entries.Entries);
        Assert.Equal(0, _unitOfWork.SaveCount);
    }

    [Fact]
    public async Task Create_OtherUserHasSameDay_Succeeds()
    {
        _entries.Entries.Add(NewEntry(_otherUserId, Today));

        var result = await _service.CreateAsync(_userId, new CreateEntryInput(Today, 5, 5, 5, null), Ct);

        Assert.True(result.IsSuccess);
        Assert.Equal(2, _entries.Entries.Count);
    }

    [Fact]
    public async Task Create_SaveHitsUniqueConstraint_ReturnsAlreadyExists()
    {
        _unitOfWork.ThrowUniqueConstraint = true;

        var result = await _service.CreateAsync(_userId, new CreateEntryInput(Today, 5, 5, 5, null), Ct);

        Assert.Equal(EntryErrors.AlreadyExists, result.Error);
    }

    [Theory]
    [InlineData("  hi  ", "hi")]
    [InlineData("   ", null)]
    [InlineData("", null)]
    [InlineData(null, null)]
    public async Task Create_Note_IsNormalized(string? note, string? expected)
    {
        var result = await _service.CreateAsync(_userId, new CreateEntryInput(Today, 5, 5, 5, note), Ct);

        Assert.Equal(expected, result.Value.Note);
    }

    [Fact]
    public async Task GetRange_FromAfterTo_ReturnsInvalidRange()
    {
        var result = await _service.GetRangeAsync(_userId, Today, Today.AddDays(-1), Ct);

        Assert.Equal(EntryErrors.InvalidRange, result.Error);
    }

    [Fact]
    public async Task GetRange_WithBounds_ReturnsOwnEntriesInclusiveNewestFirst()
    {
        _entries.Entries.AddRange(
        [
            NewEntry(_userId, Today.AddDays(-5)),
            NewEntry(_userId, Today.AddDays(-3)),
            NewEntry(_userId, Today.AddDays(-2)),
            NewEntry(_userId, Today.AddDays(-1)),
            NewEntry(_otherUserId, Today.AddDays(-2)),
        ]);

        var result = await _service.GetRangeAsync(_userId, Today.AddDays(-3), Today.AddDays(-2), Ct);

        Assert.True(result.IsSuccess);
        Assert.Equal([Today.AddDays(-2), Today.AddDays(-3)], result.Value.Select(e => e.Date));
        Assert.All(result.Value, e => Assert.Equal(_userId, e.UserId));
    }

    [Fact]
    public async Task GetRange_NoBounds_ReturnsAllOwnEntries()
    {
        _entries.Entries.AddRange([NewEntry(_userId, Today.AddDays(-400)), NewEntry(_userId, Today), NewEntry(_otherUserId, Today)]);

        var result = await _service.GetRangeAsync(_userId, null, null, Ct);

        Assert.Equal(2, result.Value.Count);
    }

    [Fact]
    public async Task GetByDate_Exists_ReturnsEntry()
    {
        var stored = NewEntry(_userId, Today);
        _entries.Entries.Add(stored);

        var result = await _service.GetByDateAsync(_userId, Today, Ct);

        Assert.Same(stored, result.Value);
    }

    [Fact]
    public async Task GetByDate_Missing_ReturnsNotFound()
    {
        var result = await _service.GetByDateAsync(_userId, Today, Ct);

        Assert.Equal(EntryErrors.NotFound, result.Error);
    }

    [Fact]
    public async Task GetByDate_OtherUsersEntry_ReturnsNotFound()
    {
        _entries.Entries.Add(NewEntry(_otherUserId, Today));

        var result = await _service.GetByDateAsync(_userId, Today, Ct);

        Assert.Equal(EntryErrors.NotFound, result.Error);
    }

    [Fact]
    public async Task Update_Exists_ReplacesAllFields()
    {
        var stored = NewEntry(_userId, Today);
        stored.Note = "old";
        _entries.Entries.Add(stored);

        var result = await _service.UpdateAsync(_userId, Today, new UpdateEntryInput(9, 8, 7, "  new  "), Ct);

        Assert.True(result.IsSuccess);
        Assert.Equal((9, 8, 7, "new"), (stored.Physical, stored.Mental, stored.Emotional, stored.Note));
        Assert.Equal(1, _unitOfWork.SaveCount);
    }

    [Fact]
    public async Task Update_InvalidRating_LeavesEntryUnchanged()
    {
        var stored = NewEntry(_userId, Today);
        _entries.Entries.Add(stored);

        var result = await _service.UpdateAsync(_userId, Today, new UpdateEntryInput(11, 8, 7, null), Ct);

        Assert.Equal(EntryErrors.InvalidRating, result.Error);
        Assert.Equal(5, stored.Physical);
        Assert.Equal(0, _unitOfWork.SaveCount);
    }

    [Fact]
    public async Task Update_Missing_ReturnsNotFound()
    {
        var result = await _service.UpdateAsync(_userId, Today, new UpdateEntryInput(5, 5, 5, null), Ct);

        Assert.Equal(EntryErrors.NotFound, result.Error);
    }

    [Fact]
    public async Task Update_OtherUsersEntry_ReturnsNotFound()
    {
        var stored = NewEntry(_otherUserId, Today);
        _entries.Entries.Add(stored);

        var result = await _service.UpdateAsync(_userId, Today, new UpdateEntryInput(9, 9, 9, null), Ct);

        Assert.Equal(EntryErrors.NotFound, result.Error);
        Assert.Equal(5, stored.Physical);
    }

    [Fact]
    public async Task Delete_Exists_RemovesEntry()
    {
        _entries.Entries.Add(NewEntry(_userId, Today));

        var result = await _service.DeleteAsync(_userId, Today, Ct);

        Assert.True(result.IsSuccess);
        Assert.Empty(_entries.Entries);
        Assert.Equal(1, _unitOfWork.SaveCount);
    }

    [Fact]
    public async Task Delete_Missing_ReturnsNotFound()
    {
        var result = await _service.DeleteAsync(_userId, Today, Ct);

        Assert.Equal(EntryErrors.NotFound, result.Error);
    }

    [Fact]
    public async Task Delete_OtherUsersEntry_ReturnsNotFoundAndKeepsIt()
    {
        _entries.Entries.Add(NewEntry(_otherUserId, Today));

        var result = await _service.DeleteAsync(_userId, Today, Ct);

        Assert.Equal(EntryErrors.NotFound, result.Error);
        Assert.Single(_entries.Entries);
    }

    private static Entry NewEntry(Guid userId, DateOnly date) => new()
    {
        UserId = userId,
        Date = date,
        Physical = 5,
        Mental = 5,
        Emotional = 5,
    };
}
