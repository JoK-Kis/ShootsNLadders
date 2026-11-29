using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ShootsNLadders.Infrastructure.Identity;

namespace ShootsNLadders.Infrastructure.Data.Configurations;

public sealed class InviteConfiguration : IEntityTypeConfiguration<Invite>
{
    public void Configure(EntityTypeBuilder<Invite> builder)
    {
        builder.ToTable("Invites");

        builder.HasKey(i => i.Id);

        builder.HasIndex(i => i.CodeHash).IsUnique();

        // Makes the "mark as used" UPDATE fail if another registration used the code first.
        builder.Property(i => i.UsedAt).IsConcurrencyToken();

        builder.HasOne<AppUser>()
            .WithMany()
            .HasForeignKey(i => i.UsedByUserId)
            .OnDelete(DeleteBehavior.SetNull);
    }
}
