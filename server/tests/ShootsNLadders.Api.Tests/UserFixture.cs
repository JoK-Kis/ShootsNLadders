namespace ShootsNLadders.Api.Tests;

public sealed class UserFixture : IAsyncLifetime
{
    public ApiFactory Factory { get; } = new();

    public HttpClient Admin { get; private set; } = null!;

    public HttpClient User { get; private set; } = null!;

    public async ValueTask InitializeAsync()
    {
        Admin = await Factory.CreateClient().LoginAsAdminAsync();
        User = await CreateUserClientAsync();
    }

    public async Task<HttpClient> CreateUserClientAsync(string timeZone = "UTC")
    {
        var inviteCode = await Admin.CreateInviteAsync();
        var client = Factory.CreateClient();
        var registration = await client.RegisterAsync(TestHelpers.NewUserName(), inviteCode, timeZone);
        return client.WithToken(registration.AccessToken);
    }

    public ValueTask DisposeAsync() => Factory.DisposeAsync();
}
