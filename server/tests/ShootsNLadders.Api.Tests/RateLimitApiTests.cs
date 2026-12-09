using System.Net;
using System.Net.Http.Json;

namespace ShootsNLadders.Api.Tests;

public sealed class RateLimitApiTests(UserFixture fixture) : IClassFixture<UserFixture>
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task AuthGroup_SixthRequestInAMinute_Returns429()
    {
        await using var factory = fixture.Factory.WithSetting("RateLimits:Auth", "5");
        var client = factory.CreateClient();

        for (var i = 0; i < 5; i++)
        {
            var allowed = await client.PostAsJsonAsync("/api/auth/login", new { userName = "x", password = "wrong passphrase" }, Ct);
            Assert.Equal(HttpStatusCode.Unauthorized, allowed.StatusCode);
        }

        var login = await client.PostAsJsonAsync("/api/auth/login", new { userName = "x", password = "wrong passphrase" }, Ct);
        var register = await client.PostAsJsonAsync("/api/auth/register", new { }, Ct);

        await ProblemAssert.HasCodeAsync(login, HttpStatusCode.TooManyRequests, "rate_limited");
        Assert.True(login.Headers.RetryAfter is not null);
        Assert.Equal(HttpStatusCode.TooManyRequests, register.StatusCode);
    }

    [Fact]
    public async Task UnknownUrl_UsesAuthLimit()
    {
        await using var factory = fixture.Factory.WithSetting("RateLimits:Auth", "2");
        var client = factory.CreateClient();

        await client.GetAsync("/api/does-not-exist", Ct);
        await client.GetAsync("/api/does-not-exist", Ct);
        var third = await client.GetAsync("/api/does-not-exist", Ct);

        Assert.Equal(HttpStatusCode.TooManyRequests, third.StatusCode);
    }
}
