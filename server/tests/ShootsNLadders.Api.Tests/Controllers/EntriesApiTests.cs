using System.Globalization;
using System.Net;
using System.Net.Http.Json;
using System.Text;
using Microsoft.Data.Sqlite;
using ShootsNLadders.Api.Dtos;

namespace ShootsNLadders.Api.Tests.Controllers;

public sealed class EntriesApiTests(UserFixture fixture) : IClassFixture<UserFixture>
{
    private readonly HttpClient _user = fixture.User;

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task List_WithoutToken_Returns401ProblemDetails()
    {
        var response = await fixture.Factory.CreateClient().GetAsync("/api/entries", Ct);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
    }

    [Fact]
    public async Task List_WithInvalidToken_Returns401()
    {
        var client = fixture.Factory.CreateClient().WithToken("not-a-real-token");

        var response = await client.GetAsync("/api/entries", Ct);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Create_Valid_Returns201WithLocationAndBody()
    {
        var response = await _user.PostAsJsonAsync("/api/entries", NewEntry("2025-01-01", note: "  hello  "), Ct);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Assert.Equal("/api/entries/2025-01-01", response.Headers.Location?.AbsolutePath);
        var entry = await response.Content.ReadFromJsonAsync<EntryResponse>(Ct);
        Assert.Equal(new DateOnly(2025, 1, 1), entry!.Date);
        Assert.Equal((7, 5, 6, 18), (entry.Physical, entry.Mental, entry.Emotional, entry.Total));
        Assert.Equal("hello", entry.Note);
    }

    [Fact]
    public async Task Create_SameDayTwice_Returns409()
    {
        await _user.PostAsJsonAsync("/api/entries", NewEntry("2025-01-02"), Ct);

        var response = await _user.PostAsJsonAsync("/api/entries", NewEntry("2025-01-02"), Ct);

        await ProblemAssert.HasCodeAsync(response, HttpStatusCode.Conflict, "entry.already_exists");
    }

    [Fact]
    public async Task Create_FutureDate_Returns400()
    {
        var future = DateOnly.FromDateTime(DateTime.UtcNow).AddDays(2).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

        var response = await _user.PostAsJsonAsync("/api/entries", NewEntry(future), Ct);

        await ProblemAssert.HasCodeAsync(response, HttpStatusCode.BadRequest, "entry.future_date");
    }

    [Fact]
    public async Task Create_RatingOutOfRange_Returns400()
    {
        var response = await _user.PostAsJsonAsync("/api/entries", NewEntry("2025-01-03", physical: 11), Ct);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Create_MissingField_Returns400()
    {
        var response = await _user.PostAsJsonAsync("/api/entries", new { date = "2025-01-04", physical = 5, emotional = 5 }, Ct);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task GetUpdateDelete_RoundTrip()
    {
        await _user.PostAsJsonAsync("/api/entries", NewEntry("2025-02-01"), Ct);

        var get = await _user.GetAsync("/api/entries/2025-02-01", Ct);
        Assert.Equal(HttpStatusCode.OK, get.StatusCode);

        var put = await _user.PutAsJsonAsync(
            "/api/entries/2025-02-01", new { physical = 1, mental = 2, emotional = 3, note = "changed" }, Ct);
        Assert.Equal(HttpStatusCode.OK, put.StatusCode);
        var updated = await put.Content.ReadFromJsonAsync<EntryResponse>(Ct);
        Assert.Equal((1, 2, 3, "changed"), (updated!.Physical, updated.Mental, updated.Emotional, updated.Note));

        var delete = await _user.DeleteAsync("/api/entries/2025-02-01", Ct);
        Assert.Equal(HttpStatusCode.NoContent, delete.StatusCode);

        var afterDelete = await _user.GetAsync("/api/entries/2025-02-01", Ct);
        await ProblemAssert.HasCodeAsync(afterDelete, HttpStatusCode.NotFound, "entry.not_found");
    }

    [Fact]
    public async Task Update_MissingDay_Returns404()
    {
        var response = await _user.PutAsJsonAsync(
            "/api/entries/2025-02-02", new { physical = 5, mental = 5, emotional = 5 }, Ct);

        await ProblemAssert.HasCodeAsync(response, HttpStatusCode.NotFound, "entry.not_found");
    }

    [Fact]
    public async Task GetByDate_InvalidDate_Returns400()
    {
        var response = await _user.GetAsync("/api/entries/not-a-date", Ct);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task List_WithRange_ReturnsDaysInRangeNewestFirst()
    {
        foreach (var date in new[] { "2025-03-01", "2025-03-02", "2025-03-03", "2025-03-04" })
            await _user.PostAsJsonAsync("/api/entries", NewEntry(date), Ct);

        var entries = await _user.GetFromJsonAsync<List<EntryResponse>>("/api/entries?from=2025-03-02&to=2025-03-03", Ct);

        Assert.Equal([new DateOnly(2025, 3, 3), new DateOnly(2025, 3, 2)], entries!.Select(e => e.Date));
    }

    [Fact]
    public async Task List_FromAfterTo_Returns400()
    {
        var response = await _user.GetAsync("/api/entries?from=2025-03-05&to=2025-03-01", Ct);

        await ProblemAssert.HasCodeAsync(response, HttpStatusCode.BadRequest, "entry.invalid_range");
    }

    [Fact]
    public async Task OtherUser_CannotSeeChangeOrDeleteEntry()
    {
        await _user.PostAsJsonAsync("/api/entries", NewEntry("2025-04-01"), Ct);
        var other = await fixture.CreateUserClientAsync();

        var get = await other.GetAsync("/api/entries/2025-04-01", Ct);
        var put = await other.PutAsJsonAsync("/api/entries/2025-04-01", new { physical = 1, mental = 1, emotional = 1 }, Ct);
        var delete = await other.DeleteAsync("/api/entries/2025-04-01", Ct);
        var list = await other.GetFromJsonAsync<List<EntryResponse>>("/api/entries", Ct);

        Assert.Equal(HttpStatusCode.NotFound, get.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, put.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, delete.StatusCode);
        Assert.Empty(list!);
        var own = await _user.GetFromJsonAsync<EntryResponse>("/api/entries/2025-04-01", Ct);
        Assert.Equal(7, own!.Physical);
    }

    [Fact]
    public async Task Create_StoresRatingsAndNoteEncrypted()
    {
        await _user.PostAsJsonAsync("/api/entries", NewEntry("2025-05-01", note: "secret note"), Ct);

        await using var connection = new SqliteConnection(fixture.Factory.ConnectionString);
        await connection.OpenAsync(Ct);
        await using var command = connection.CreateCommand();
        command.CommandText = "SELECT Physical, Note FROM Entries WHERE Date = '2025-05-01'";
        await using var reader = await command.ExecuteReaderAsync(Ct);

        Assert.True(await reader.ReadAsync(Ct));
        var physical = (byte[])reader["Physical"];
        var note = (byte[])reader["Note"];
        Assert.Equal(1 + 12 + 16 + sizeof(int), physical.Length);
        Assert.Equal(1, physical[0]);
        Assert.DoesNotContain("secret note", Encoding.UTF8.GetString(note));
    }

    private static object NewEntry(string date, int physical = 7, string? note = null)
        => new { date, physical, mental = 5, emotional = 6, note };
}
