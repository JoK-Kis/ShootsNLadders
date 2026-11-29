using Microsoft.AspNetCore.Identity;

namespace ShootsNLadders.Infrastructure.Identity;

public sealed class PasswordPolicyValidator : IPasswordValidator<AppUser>
{
    public const int MinLength = 12;
    public const int MaxLength = 128;

    private static readonly Lazy<HashSet<string>> CommonPasswords = new(LoadCommonPasswords);

    public Task<IdentityResult> ValidateAsync(UserManager<AppUser> manager, AppUser user, string? password)
    {
        if (string.IsNullOrEmpty(password))
            return Task.FromResult(IdentityResult.Success);

        var errors = new List<IdentityError>();
        if (password.Length > MaxLength)
            errors.Add(new IdentityError { Code = "PasswordTooLong", Description = $"Passwords can be at most {MaxLength} characters." });
        if (string.Equals(password, user.UserName, StringComparison.OrdinalIgnoreCase))
            errors.Add(new IdentityError { Code = "PasswordSameAsUserName", Description = "The password can't be the same as the username." });
        if (CommonPasswords.Value.Contains(password))
            errors.Add(new IdentityError { Code = "PasswordTooCommon", Description = "This password is too common. Try a longer phrase of unrelated words." });

        return Task.FromResult(errors.Count == 0 ? IdentityResult.Success : IdentityResult.Failed([.. errors]));
    }

    private static HashSet<string> LoadCommonPasswords()
    {
        using var stream = typeof(PasswordPolicyValidator).Assembly
            .GetManifestResourceStream("ShootsNLadders.Infrastructure.Identity.common-passwords.txt")
            ?? throw new InvalidOperationException("The common-passwords list is missing from the assembly.");
        using var reader = new StreamReader(stream);

        var set = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        while (reader.ReadLine() is { } line)
        {
            if (line.Length > 0 && !line.StartsWith('#'))
                set.Add(line);
        }

        return set;
    }
}
