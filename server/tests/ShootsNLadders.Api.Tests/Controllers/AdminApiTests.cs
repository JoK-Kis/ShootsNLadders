using System.Net;
using System.Net.Http.Json;
using Microsoft.Extensions.Time.Testing;
using ShootsNLadders.Api.Dtos;

namespace ShootsNLadders.Api.Tests.Controllers;

public sealed class AdminApiTests(UserFixture fixture) : IClassFixture<UserFixture>
{
    private const string NewPassword = "a brand new passphrase";

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Invites_RegularUser_Returns403()
    {
        var response = await fixture.User.PostAsync("/api/admin/invites", null, Ct);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task Invites_WithoutToken_Returns401()
    {
        var response = await fixture.Factory.CreateClient().GetAsync("/api/admin/invites", Ct);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Invites_ListShowsWhoUsedThem()
    {
        var invite = await CreateInviteAsync();
        var userName = TestHelpers.NewUserName();
        await fixture.Factory.CreateClient().RegisterAsync(userName, invite.Code);

        var invites = await fixture.Admin.GetFromJsonAsync<List<InviteResponse>>("/api/admin/invites", Ct);

        var listed = Assert.Single(invites!, i => i.Id == invite.Id);
        Assert.Equal(userName, listed.UsedBy);
        Assert.NotNull(listed.UsedAt);
    }

    [Fact]
    public async Task Invites_RevokedInviteCannotBeUsed()
    {
        var invite = await CreateInviteAsync();

        var revoke = await fixture.Admin.DeleteAsync($"/api/admin/invites/{invite.Id}", Ct);
        var register = await fixture.Factory.CreateClient().PostAsJsonAsync(
            "/api/auth/register",
            new { userName = TestHelpers.NewUserName(), password = TestHelpers.UserPassword, inviteCode = invite.Code, timeZone = "UTC" },
            Ct);

        Assert.Equal(HttpStatusCode.NoContent, revoke.StatusCode);
        await ProblemAssert.HasCodeAsync(register, HttpStatusCode.BadRequest, "auth.invalid_invite");
    }

    [Fact]
    public async Task Invites_RevokeUsedInvite_Returns409()
    {
        var invite = await CreateInviteAsync();
        await fixture.Factory.CreateClient().RegisterAsync(TestHelpers.NewUserName(), invite.Code);

        var response = await fixture.Admin.DeleteAsync($"/api/admin/invites/{invite.Id}", Ct);

        await ProblemAssert.HasCodeAsync(response, HttpStatusCode.Conflict, "invite.already_used");
    }

    [Fact]
    public async Task Invites_RevokeUnknown_Returns404()
    {
        var response = await fixture.Admin.DeleteAsync($"/api/admin/invites/{Guid.NewGuid()}", Ct);

        await ProblemAssert.HasCodeAsync(response, HttpStatusCode.NotFound, "invite.not_found");
    }

    [Fact]
    public async Task ResetCode_LetsUserResetPassword()
    {
        var userName = TestHelpers.NewUserName();
        await fixture.Factory.CreateClient().RegisterAsync(userName, await fixture.Admin.CreateInviteAsync());

        var issued = await fixture.Admin.PostAsync($"/api/admin/users/{userName}/reset-code", null, Ct);
        var code = await issued.Content.ReadFromJsonAsync<ResetCodeResponse>(Ct);
        var reset = await ResetPasswordAsync(fixture.Factory.CreateClient(), userName, code!.Code);

        Assert.Equal(HttpStatusCode.OK, reset.StatusCode);
        await fixture.Factory.CreateClient().LoginAsync(userName, NewPassword);
    }

    [Fact]
    public async Task ResetCode_UnknownUser_Returns404()
    {
        var response = await fixture.Admin.PostAsync("/api/admin/users/nobody-by-this-name/reset-code", null, Ct);

        await ProblemAssert.HasCodeAsync(response, HttpStatusCode.NotFound, "auth.user_not_found");
    }

    [Fact]
    public async Task ResetCode_RegularUser_Returns403()
    {
        var response = await fixture.User.PostAsync($"/api/admin/users/{ApiFactory.AdminUserName}/reset-code", null, Ct);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task ResetCode_ExpiresAfter24Hours()
    {
        var time = new FakeTimeProvider(DateTimeOffset.UtcNow);
        await using var factory = fixture.Factory.WithTime(time);
        var admin = await factory.CreateClient().LoginAsAdminAsync();
        var userName = TestHelpers.NewUserName();
        await factory.CreateClient().RegisterAsync(userName, await admin.CreateInviteAsync());
        var issued = await admin.PostAsync($"/api/admin/users/{userName}/reset-code", null, Ct);
        var code = await issued.Content.ReadFromJsonAsync<ResetCodeResponse>(Ct);

        time.Advance(TimeSpan.FromHours(24) + TimeSpan.FromSeconds(1));
        var reset = await ResetPasswordAsync(factory.CreateClient(), userName, code!.Code);

        await ProblemAssert.HasCodeAsync(reset, HttpStatusCode.Unauthorized, "auth.invalid_recovery_code");
    }

    private async Task<CreatedInviteResponse> CreateInviteAsync()
    {
        var response = await fixture.Admin.PostAsync("/api/admin/invites", null, Ct);
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<CreatedInviteResponse>(Ct))!;
    }

    private static Task<HttpResponseMessage> ResetPasswordAsync(HttpClient client, string userName, string recoveryCode)
        => client.PostAsJsonAsync(
            "/api/auth/reset-password", new { userName, recoveryCode, newPassword = NewPassword }, Ct);
}
