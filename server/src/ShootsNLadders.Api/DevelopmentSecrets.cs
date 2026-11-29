namespace ShootsNLadders.Api;

public static class DevelopmentSecrets
{
    private static readonly (string Key, string Value)[] PublicValues =
    [
        ("Jwt:SigningKey", "DEV-ONLY-jwt-signing-key-not-for-production-0123456789"),
        ("Encryption:Key", "V8ILlRwBgnBvBFFeQzxJGlPfQKS9Ah+vwlK0XSvzao0="),
        ("Admin:Password", "dev"),
    ];

    public static void EnsureNotUsedOutsideDevelopment(IConfiguration configuration, IHostEnvironment environment)
    {
        if (environment.IsDevelopment())
            return;

        var leaked = PublicValues.Where(p => configuration[p.Key] == p.Value).Select(p => p.Key).ToList();
        if (leaked.Count > 0)
        {
            throw new InvalidOperationException(
                "These settings still have the public development values from .env.example: "
                + string.Join(", ", leaked));
        }
    }
}
