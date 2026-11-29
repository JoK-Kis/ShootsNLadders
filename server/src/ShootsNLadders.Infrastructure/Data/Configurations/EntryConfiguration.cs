using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ShootsNLadders.Core.Entities;
using ShootsNLadders.Infrastructure.Identity;

namespace ShootsNLadders.Infrastructure.Data.Configurations;

public sealed class EntryConfiguration : IEntityTypeConfiguration<Entry>
{
    public void Configure(EntityTypeBuilder<Entry> builder)
    {
        builder.ToTable("Entries", table => table.HasCheckConstraint(
            "CK_Entries_Ratings",
            $"Physical BETWEEN {Entry.MinRating} AND {Entry.MaxRating} " +
            $"AND Mental BETWEEN {Entry.MinRating} AND {Entry.MaxRating} " +
            $"AND Emotional BETWEEN {Entry.MinRating} AND {Entry.MaxRating}"));

        builder.HasKey(e => e.Id);

        builder.HasOne<AppUser>()
            .WithMany()
            .HasForeignKey(e => e.UserId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasIndex(e => new { e.UserId, e.Date }).IsUnique();

        // SQLite doesn't enforce this; the DTO does (see redflags.md).
        builder.Property(e => e.Note).HasMaxLength(Entry.NoteMaxLength);

        builder.Ignore(e => e.Total);
    }
}
