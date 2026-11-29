using Microsoft.AspNetCore.Identity;

namespace ShootsNLadders.Infrastructure.Identity;

public sealed class AppUser : IdentityUser<Guid>
{
    public string TimeZoneId { get; set; } = "UTC";
}
