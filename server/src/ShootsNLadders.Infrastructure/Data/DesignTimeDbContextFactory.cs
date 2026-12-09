using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using Microsoft.Extensions.Options;
using ShootsNLadders.Infrastructure.Security;

namespace ShootsNLadders.Infrastructure.Data;

public sealed class DesignTimeDbContextFactory : IDesignTimeDbContextFactory<AppDbContext>
{
    private const string DefaultConnectionString = "Data Source=shootsnladders.db";

    public AppDbContext CreateDbContext(string[] args)
    {
        var connectionString = Environment.GetEnvironmentVariable("ConnectionStrings__Default") ?? DefaultConnectionString;
        var options = new DbContextOptionsBuilder<AppDbContext>().UseSqlite(connectionString).Options;

        // Migrations only change the schema and never encrypt or decrypt, so a throwaway key is safe here.
        var throwawayKey = Convert.ToBase64String(new byte[FieldEncryptor.KeyLength]);
        var encryptor = new FieldEncryptor(Options.Create(new EncryptionOptions { Key = throwawayKey }));

        return new AppDbContext(options, encryptor);
    }
}
