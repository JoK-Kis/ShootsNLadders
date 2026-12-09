using System.Globalization;
using System.Security.Claims;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.Mvc.Controllers;
using Microsoft.AspNetCore.Mvc.Infrastructure;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.JsonWebTokens;

namespace ShootsNLadders.Api.RateLimiting;

public static class RateLimitPolicies
{
    private static readonly TimeSpan Window = TimeSpan.FromMinutes(1);

    public static RateLimitPartition<string> PerIp(HttpContext context, Func<RateLimitOptions, int> limit)
        => Partition(context.Connection.RemoteIpAddress?.ToString() ?? "unknown", context, limit);

    public static RateLimitPartition<string> PerUser(HttpContext context, Func<RateLimitOptions, int> limit)
        => Partition(
            context.User.FindFirstValue(JwtRegisteredClaimNames.Sub)
                ?? context.Connection.RemoteIpAddress?.ToString()
                ?? "unknown",
            context,
            limit);

    public static RateLimitPartition<string> Fallback(HttpContext context)
        => context.GetEndpoint()?.Metadata.GetMetadata<EnableRateLimitingAttribute>() is null
            ? PerIp(context, o => o.Auth)
            : RateLimitPartition.GetNoLimiter("");

    public static async ValueTask OnRejected(OnRejectedContext rejected, CancellationToken ct)
    {
        var http = rejected.HttpContext;
        var retryAfter = rejected.Lease.TryGetMetadata(MetadataName.RetryAfter, out var wait) ? wait : Window;
        http.Response.Headers.RetryAfter = ((int)Math.Ceiling(retryAfter.TotalSeconds)).ToString(CultureInfo.InvariantCulture);

        var problem = http.RequestServices.GetRequiredService<ProblemDetailsFactory>().CreateProblemDetails(
            http,
            statusCode: StatusCodes.Status429TooManyRequests,
            title: "Too many requests",
            detail: "Too many requests. Try again later.");
        problem.Extensions["code"] = "rate_limited";

        await Results.Problem(problem).ExecuteAsync(http);
    }

    public static void EnsureEveryEndpointHasGroup(IEndpointRouteBuilder app)
    {
        var missing = app.DataSources
            .SelectMany(source => source.Endpoints)
            .Where(e => e.Metadata.GetMetadata<ControllerActionDescriptor>() is not null)
            .Where(e => e.Metadata.GetMetadata<EnableRateLimitingAttribute>() is null
                || e.Metadata.GetMetadata<DisableRateLimitingAttribute>() is not null)
            .Select(e => e.DisplayName)
            .ToList();

        if (missing.Count > 0)
        {
            throw new InvalidOperationException(
                "Every endpoint needs [EnableRateLimiting(RateLimitGroups.X)] and none may use [DisableRateLimiting]: "
                + string.Join(", ", missing));
        }
    }

    private static RateLimitPartition<string> Partition(
        string key, HttpContext context, Func<RateLimitOptions, int> limit)
    {
        var permits = limit(context.RequestServices.GetRequiredService<IOptions<RateLimitOptions>>().Value);
        return RateLimitPartition.GetSlidingWindowLimiter(key, _ => new SlidingWindowRateLimiterOptions
        {
            PermitLimit = permits,
            Window = Window,
            SegmentsPerWindow = 6,
            QueueLimit = 0,
        });
    }
}
