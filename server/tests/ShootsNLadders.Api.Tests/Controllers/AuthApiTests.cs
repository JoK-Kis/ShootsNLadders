using System.Net;
using System.Net.Http.Json;
using Microsoft.IdentityModel.JsonWebTokens;
using ShootsNLadders.Api.Dtos;

namespace ShootsNLadders.Api.Tests.Controllers;

public sealed class AuthApiTests(UserFixture fixture) : IClassFixture<UserFixture>
{
    private const string NewPassword = "a brand new passphrase";

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Register_SetsSecureHttpOnlyRefreshCookie()
    {
        var client = fixture.Factory.CreateHttpsClient();
        var inviteCode = await fixture.Admin.CreateInviteAsync();

        var response = await client.PostAsJsonAsync(
            "/api/auth/register",
            new { userName = TestHelpers.NewUserName(), password = TestHelpers.UserPassword, inviteCode, timeZone = "UTC" },
            Ct);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var cookie = Assert.Single(response.Headers.GetValues("Set-Cookie")).ToLowerInvariant();
        Assert.StartsWith("refresh_token=", cookie);
        Assert.Contains("path=/api/auth", cookie);
        Assert.Contains("secure", cookie);
        Assert.Contains("httponly", cookie);
        Assert.Contains("samesite=strict", cookie);
    }

    [Theory]
    [InlineData("short pass")]
    [InlineData("password1234")]
    public async Task Register_WeakPassword_Returns400AndKeepsInviteUsable(string password)
    {
        var inviteCode = await fixture.Admin.CreateInviteAsync();

        var response = await fixture.Factory.CreateClient().PostAsJsonAsync(
            "/api/auth/register",
            new { userName = TestHelpers.NewUserName(), password, inviteCode, timeZone = "UTC" },
            Ct);

        await ProblemAssert.HasCodeAsync(response, HttpStatusCode.BadRequest, "auth.weak_password");
        await fixture.Factory.CreateClient().RegisterAsync(TestHelpers.NewUserName(), inviteCode);
    }

    [Fact]
    public async Task Register_PasswordEqualToUserName_Returns400()
    {
        var userName = TestHelpers.NewUserName();
        var inviteCode = await fixture.Admin.CreateInviteAsync();

        var response = await fixture.Factory.CreateClient().PostAsJsonAsync(
            "/api/auth/register", new { userName, password = userName, inviteCode, timeZone = "UTC" }, Ct);

        await ProblemAssert.HasCodeAsync(response, HttpStatusCode.BadRequest, "auth.weak_password");
    }

    [Fact]
    public async Task Register_UsedInvite_Returns400()
    {
        var inviteCode = await fixture.Admin.CreateInviteAsync();
        await fixture.Factory.CreateClient().RegisterAsync(TestHelpers.NewUserName(), inviteCode);

        var response = await fixture.Factory.CreateClient().PostAsJsonAsync(
            "/api/auth/register",
            new { userName = TestHelpers.NewUserName(), password = TestHelpers.UserPassword, inviteCode, timeZone = "UTC" },
            Ct);

        await ProblemAssert.HasCodeAsync(response, HttpStatusCode.BadRequest, "auth.invalid_invite");
    }

    [Fact]
    public async Task Register_LowercaseInviteCode_Works()
    {
        var inviteCode = await fixture.Admin.CreateInviteAsync();

        await fixture.Factory.CreateClient().RegisterAsync(TestHelpers.NewUserName(), inviteCode.ToLowerInvariant());
    }

    [Fact]
    public async Task Register_TakenUserName_Returns409()
    {
        var userName = TestHelpers.NewUserName();
        await fixture.Factory.CreateClient().RegisterAsync(userName, await fixture.Admin.CreateInviteAsync());
        var inviteCode = await fixture.Admin.CreateInviteAsync();

        var response = await fixture.Factory.CreateClient().PostAsJsonAsync(
            "/api/auth/register", new { userName, password = TestHelpers.UserPassword, inviteCode, timeZone = "UTC" }, Ct);

        await ProblemAssert.HasCodeAsync(response, HttpStatusCode.Conflict, "auth.username_taken");
    }

    [Fact]
    public async Task Register_UnknownTimeZone_Returns400()
    {
        var inviteCode = await fixture.Admin.CreateInviteAsync();

        var response = await fixture.Factory.CreateClient().PostAsJsonAsync(
            "/api/auth/register",
            new { userName = TestHelpers.NewUserName(), password = TestHelpers.UserPassword, inviteCode, timeZone = "Mars/Olympus" },
            Ct);

        await ProblemAssert.HasCodeAsync(response, HttpStatusCode.BadRequest, "user.invalid_time_zone");
    }

    [Theory]
    [InlineData(ApiFactory.AdminUserName, "wrong passphrase here")]
    [InlineData("nobody-by-this-name", "wrong passphrase here")]
    public async Task Login_WrongCredentials_Returns401WithSameCode(string userName, string password)
    {
        var response = await fixture.Factory.CreateClient().PostAsJsonAsync("/api/auth/login", new { userName, password }, Ct);

        await ProblemAssert.HasCodeAsync(response, HttpStatusCode.Unauthorized, "auth.invalid_credentials");
    }

    [Fact]
    public async Task Refresh_RotatesTokenAndKeepsWorking()
    {
        var client = await NewCookieClientAsync();

        var first = await client.PostAsync("/api/auth/refresh", null, Ct);
        var second = await client.PostAsync("/api/auth/refresh", null, Ct);

        Assert.Equal(HttpStatusCode.OK, first.StatusCode);
        Assert.Equal(HttpStatusCode.OK, second.StatusCode);
        Assert.NotEqual(RefreshCookieValue(first), RefreshCookieValue(second));
        var tokens = await second.Content.ReadFromJsonAsync<AuthResponse>(Ct);
        var entries = await fixture.Factory.CreateClient().WithToken(tokens!.AccessToken).GetAsync("/api/entries", Ct);
        Assert.Equal(HttpStatusCode.OK, entries.StatusCode);
    }

    [Fact]
    public async Task Refresh_ReplayedOldToken_RevokesWholeSession()
    {
        var client = await NewCookieClientAsync();
        var oldToken = RefreshCookieValue(await client.PostAsync("/api/auth/refresh", null, Ct));
        await client.PostAsync("/api/auth/refresh", null, Ct);

        var replay = await SendRefreshCookieAsync(oldToken);
        var current = await client.PostAsync("/api/auth/refresh", null, Ct);

        await ProblemAssert.HasCodeAsync(replay, HttpStatusCode.Unauthorized, "auth.invalid_refresh_token");
        await ProblemAssert.HasCodeAsync(current, HttpStatusCode.Unauthorized, "auth.invalid_refresh_token");
    }

    [Fact]
    public async Task Refresh_WithoutCookie_Returns401()
    {
        var response = await fixture.Factory.CreateHttpsClient().PostAsync("/api/auth/refresh", null, Ct);

        await ProblemAssert.HasCodeAsync(response, HttpStatusCode.Unauthorized, "auth.invalid_refresh_token");
    }

    [Fact]
    public async Task Logout_EndsSession()
    {
        var client = await NewCookieClientAsync();

        var logout = await client.PostAsync("/api/auth/logout", null, Ct);
        var refresh = await client.PostAsync("/api/auth/refresh", null, Ct);

        Assert.Equal(HttpStatusCode.NoContent, logout.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, refresh.StatusCode);
    }

    [Fact]
    public async Task ResetPassword_WithRecoveryCode_ChangesPasswordAndRevokesSessions()
    {
        var userName = TestHelpers.NewUserName();
        var client = fixture.Factory.CreateHttpsClient();
        var registration = await client.RegisterAsync(userName, await fixture.Admin.CreateInviteAsync());

        var reset = await ResetPasswordAsync(userName, registration.RecoveryCodes[0]);

        Assert.Equal(HttpStatusCode.OK, reset.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.PostAsync("/api/auth/refresh", null, Ct)).StatusCode);
        await fixture.Factory.CreateClient().LoginAsync(userName, NewPassword);
        var oldLogin = await fixture.Factory.CreateClient().PostAsJsonAsync(
            "/api/auth/login", new { userName, password = TestHelpers.UserPassword }, Ct);
        Assert.Equal(HttpStatusCode.Unauthorized, oldLogin.StatusCode);
    }

    [Fact]
    public async Task ResetPassword_CodeWorksOnlyOnce()
    {
        var userName = TestHelpers.NewUserName();
        var registration = await fixture.Factory.CreateClient().RegisterAsync(userName, await fixture.Admin.CreateInviteAsync());
        await ResetPasswordAsync(userName, registration.RecoveryCodes[0]);

        var again = await ResetPasswordAsync(userName, registration.RecoveryCodes[0]);

        await ProblemAssert.HasCodeAsync(again, HttpStatusCode.Unauthorized, "auth.invalid_recovery_code");
    }

    [Fact]
    public async Task ResetPassword_CodeOfAnotherUser_Returns401()
    {
        var registration = await fixture.Factory.CreateClient().RegisterAsync(
            TestHelpers.NewUserName(), await fixture.Admin.CreateInviteAsync());

        var response = await ResetPasswordAsync(ApiFactory.AdminUserName, registration.RecoveryCodes[0]);

        await ProblemAssert.HasCodeAsync(response, HttpStatusCode.Unauthorized, "auth.invalid_recovery_code");
    }

    [Fact]
    public async Task RegenerateRecoveryCodes_ReplacesOldCodes()
    {
        var userName = TestHelpers.NewUserName();
        var client = fixture.Factory.CreateClient();
        var registration = await client.RegisterAsync(userName, await fixture.Admin.CreateInviteAsync());
        client.WithToken(registration.AccessToken);

        var wrong = await client.PostAsJsonAsync("/api/auth/recovery-codes", new { password = "not my passphrase" }, Ct);
        var right = await client.PostAsJsonAsync("/api/auth/recovery-codes", new { password = TestHelpers.UserPassword }, Ct);

        await ProblemAssert.HasCodeAsync(wrong, HttpStatusCode.BadRequest, "auth.password_incorrect");
        var codes = await right.Content.ReadFromJsonAsync<RecoveryCodesResponse>(Ct);
        Assert.Equal(8, codes!.RecoveryCodes.Count);
        Assert.Equal(HttpStatusCode.Unauthorized, (await ResetPasswordAsync(userName, registration.RecoveryCodes[0])).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await ResetPasswordAsync(userName, codes.RecoveryCodes[0])).StatusCode);
    }

    [Fact]
    public async Task UpdateTimeZone_ValidAndInvalid()
    {
        var valid = await fixture.User.PutAsJsonAsync("/api/me/time-zone", new { timeZone = "Europe/Vilnius" }, Ct);
        var invalid = await fixture.User.PutAsJsonAsync("/api/me/time-zone", new { timeZone = "Mars/Olympus" }, Ct);

        Assert.Equal(HttpStatusCode.NoContent, valid.StatusCode);
        await ProblemAssert.HasCodeAsync(invalid, HttpStatusCode.BadRequest, "user.invalid_time_zone");
    }

    [Fact]
    public async Task AccessToken_IsValidForTenMinutes()
    {
        var tokens = await fixture.Factory.CreateClient().LoginAsync(ApiFactory.AdminUserName, ApiFactory.AdminPassword);

        var jwt = new JsonWebToken(tokens.AccessToken);

        Assert.Equal(TimeSpan.FromMinutes(10), jwt.ValidTo - jwt.IssuedAt);
        Assert.Equal(jwt.ValidTo, tokens.AccessTokenExpiresAt, TimeSpan.FromSeconds(1));
    }

    private async Task<HttpClient> NewCookieClientAsync()
    {
        var client = fixture.Factory.CreateHttpsClient();
        await client.RegisterAsync(TestHelpers.NewUserName(), await fixture.Admin.CreateInviteAsync());
        return client;
    }

    private async Task<HttpResponseMessage> SendRefreshCookieAsync(string token)
    {
        var client = fixture.Factory.CreateClient(new() { BaseAddress = new Uri("https://localhost"), HandleCookies = false });
        var request = new HttpRequestMessage(HttpMethod.Post, "/api/auth/refresh");
        request.Headers.Add("Cookie", $"refresh_token={token}");
        return await client.SendAsync(request, Ct);
    }

    private Task<HttpResponseMessage> ResetPasswordAsync(string userName, string recoveryCode)
        => fixture.Factory.CreateClient().PostAsJsonAsync(
            "/api/auth/reset-password", new { userName, recoveryCode, newPassword = NewPassword }, Ct);

    private static string RefreshCookieValue(HttpResponseMessage response)
    {
        var cookie = response.Headers.GetValues("Set-Cookie").Single(c => c.StartsWith("refresh_token=", StringComparison.Ordinal));
        return cookie["refresh_token=".Length..cookie.IndexOf(';')];
    }
}
