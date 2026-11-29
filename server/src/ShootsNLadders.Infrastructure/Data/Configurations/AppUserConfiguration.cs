using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ShootsNLadders.Infrastructure.Identity;

namespace ShootsNLadders.Infrastructure.Data.Configurations;

public sealed class AppUserConfiguration : IEntityTypeConfiguration<AppUser>
{
    public void Configure(EntityTypeBuilder<AppUser> builder)
    {
        builder.Property(u => u.TimeZoneId).HasMaxLength(100).HasDefaultValue("UTC");
    }
}
