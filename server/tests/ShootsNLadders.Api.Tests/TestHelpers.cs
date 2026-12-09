using System.Net.Http.Headers;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Time.Testing;
using ShootsNLadders.Api.Dtos;

namespace ShootsNLadders.Api.Tests;

public static class TestHelpers
{
    public const string UserPassword = "test user passphrase";

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    public static string NewUserName() => $"user-{Guid.NewGuid():N}";

    public static HttpClient CreateHttpsClient(this WebApplicationFactory<Program> factory)
        => factory.CreateClient(new WebApplicationFactoryClientOptions { BaseAddress = new Uri("https://localhost") });

    public static WebApplicationFactory<Program> WithSetting(this WebApplicationFactory<Program> factory, string key, string value)
        => factory.WithWebHostBuilder(builder => builder.UseSetting(key, value));

    public static WebApplicationFactory<Program> WithTime(this WebApplicationFactory<Program> factory, FakeTimeProvider time)
        => factory.WithWebHostBuilder(builder => builder.ConfigureTestServices(services => services.AddSingleton<TimeProvider>(time)));

    public static HttpClient WithToken(this HttpClient client, string accessToken)
    {
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
        return client;
    }

    public static async Task<AuthResponse> LoginAsync(this HttpClient client, string userName, string password)
    {
        var response = await client.PostAsJsonAsync("/api/auth/login", new { userName, password }, Ct);
        return await ReadSuccessAsync<AuthResponse>(response);
    }

    public static async Task<HttpClient> LoginAsAdminAsync(this HttpClient client)
    {
        var tokens = await client.LoginAsync(ApiFactory.AdminUserName, ApiFactory.AdminPassword);
        return client.WithToken(tokens.AccessToken);
    }

    public static async Task<string> CreateInviteAsync(this HttpClient adminClient)
    {
        var response = await adminClient.PostAsync("/api/admin/invites", null, Ct);
        return (await ReadSuccessAsync<CreatedInviteResponse>(response)).Code;
    }

    public static async Task<RegisterResponse> RegisterAsync(
        this HttpClient client, string userName, string inviteCode, string timeZone = "UTC", string password = UserPassword)
    {
        var response = await client.PostAsJsonAsync(
            "/api/auth/register", new { userName, password, inviteCode, timeZone }, Ct);
        return await ReadSuccessAsync<RegisterResponse>(response);
    }

    private static async Task<T> ReadSuccessAsync<T>(HttpResponseMessage response)
    {
        if (!response.IsSuccessStatusCode)
        {
            var body = await response.Content.ReadAsStringAsync(Ct);
            throw new HttpRequestException($"{(int)response.StatusCode} from {response.RequestMessage?.RequestUri}: {body}");
        }

        return (await response.Content.ReadFromJsonAsync<T>(Ct))!;
    }
}
