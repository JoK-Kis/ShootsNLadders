using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace ShootsNLadders.Infrastructure.Identity;

public sealed class AdminSeeder(
    UserManager<AppUser> users,
    RoleManager<IdentityRole<Guid>> roles,
    IConfiguration configuration,
    ILogger<AdminSeeder> logger)
{
    public async Task SeedAsync(bool skipPasswordRules)
    {
        var userName = configuration["Admin:UserName"];
        var password = configuration["Admin:Password"];
        if (string.IsNullOrWhiteSpace(userName) || string.IsNullOrWhiteSpace(password))
            return;

        if (!await roles.RoleExistsAsync(Roles.Admin))
            await roles.CreateAsync(new IdentityRole<Guid>(Roles.Admin));

        if (await users.FindByNameAsync(userName) is not null)
            return;

        var timeZone = configuration["Admin:TimeZone"] ?? "UTC";
        if (!TimeZoneInfo.TryFindSystemTimeZoneById(timeZone, out _))
            throw new InvalidOperationException($"Admin:TimeZone '{timeZone}' is not a known time zone.");

        var admin = new AppUser { UserName = userName, TimeZoneId = timeZone };
        IdentityResult created;
        if (skipPasswordRules)
        {
            admin.PasswordHash = users.PasswordHasher.HashPassword(admin, password);
            created = await users.CreateAsync(admin);
        }
        else
        {
            created = await users.CreateAsync(admin, password);
        }
        if (!created.Succeeded)
        {
            throw new InvalidOperationException(
                "Could not create the admin user: " + string.Join(" ", created.Errors.Select(e => e.Description)));
        }

        await users.AddToRoleAsync(admin, Roles.Admin);
        logger.LogInformation("Created admin user {UserName}.", userName);
    }
}
