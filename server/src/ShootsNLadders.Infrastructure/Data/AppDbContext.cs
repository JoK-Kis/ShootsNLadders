using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using ShootsNLadders.Core.Common;
using ShootsNLadders.Core.Entities;
using ShootsNLadders.Core.Interfaces;
using ShootsNLadders.Infrastructure.Data.Configurations;
using ShootsNLadders.Infrastructure.Identity;
using ShootsNLadders.Infrastructure.Security;

namespace ShootsNLadders.Infrastructure.Data;

public sealed class AppDbContext(DbContextOptions<AppDbContext> options, FieldEncryptor encryptor)
    : IdentityDbContext<AppUser, IdentityRole<Guid>, Guid>(options), IUnitOfWork
{
    private const int SqliteConstraintUnique = 2067;

    public DbSet<Entry> Entries => Set<Entry>();

    public DbSet<UserSession> UserSessions => Set<UserSession>();

    public DbSet<Invite> Invites => Set<Invite>();

    public DbSet<RecoveryCode> RecoveryCodes => Set<RecoveryCode>();

    public override async Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            return await base.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException ex) when (ex.InnerException is SqliteException
        {
            SqliteExtendedErrorCode: SqliteConstraintUnique
        })
        {
            throw new UniqueConstraintException("A unique constraint was violated while saving.", ex);
        }
    }

    // The scan's warning about skipping EntryConfiguration is expected; it's applied by hand below.
    protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
        => optionsBuilder.ConfigureWarnings(w => w.Ignore(CoreEventId.SkippedEntityTypeConfigurationWarning));

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);

        // Skipped by the scan above because it needs the encryptor, so applied by hand.
        modelBuilder.ApplyConfiguration(new EntryConfiguration(encryptor));
    }
}
