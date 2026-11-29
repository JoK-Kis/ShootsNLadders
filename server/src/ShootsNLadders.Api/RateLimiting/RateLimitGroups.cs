namespace ShootsNLadders.Api.RateLimiting;

public static class RateLimitGroups
{
    public const string Auth = "auth";
    public const string Session = "session";
    public const string Write = "write";
    public const string Read = "read";
    public const string Admin = "admin";
}
