using System.Text;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;
using ShootsNLadders.Core.Entities;
using ShootsNLadders.Infrastructure.Identity;
using ShootsNLadders.Infrastructure.Security;

namespace ShootsNLadders.Infrastructure.Data.Configurations;

public sealed class EntryConfiguration(FieldEncryptor encryptor) : IEntityTypeConfiguration<Entry>
{
    public void Configure(EntityTypeBuilder<Entry> builder)
    {
        builder.ToTable("Entries");

        builder.HasKey(e => e.Id);

        builder.HasOne<AppUser>()
            .WithMany()
            .HasForeignKey(e => e.UserId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasIndex(e => new { e.UserId, e.Date }).IsUnique();

        var encryptedInt = new ValueConverter<int, byte[]>(
            value => encryptor.Encrypt(BitConverter.GetBytes(value)),
            stored => BitConverter.ToInt32(encryptor.Decrypt(stored)));
        var encryptedString = new ValueConverter<string?, byte[]?>(
            value => value == null ? null : encryptor.Encrypt(Encoding.UTF8.GetBytes(value)),
            stored => stored == null ? null : Encoding.UTF8.GetString(encryptor.Decrypt(stored)));

        builder.Property(e => e.Physical).HasConversion(encryptedInt);
        builder.Property(e => e.Mental).HasConversion(encryptedInt);
        builder.Property(e => e.Emotional).HasConversion(encryptedInt);
        builder.Property(e => e.Note).HasConversion(encryptedString);

        builder.Ignore(e => e.Total);
    }
}
