using System.Security.Cryptography;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using ShootsNLadders.Infrastructure.Data;
using ShootsNLadders.Infrastructure.Security;

namespace ShootsNLadders.Api.Tests;

public sealed class ApiFactory : WebApplicationFactory<Program>
{
    public const string AdminUserName = "test-admin";
    public const string AdminPassword = "test admin passphrase";

    private readonly string _databasePath = Path.Combine(Path.GetTempPath(), $"shootsnladders-test-{Guid.NewGuid():N}.db");
    private readonly string _encryptionKey = Convert.ToBase64String(RandomNumberGenerator.GetBytes(FieldEncryptor.KeyLength));

    public string ConnectionString => $"Data Source={_databasePath}";

    public ApiFactory()
    {
        var encryptor = new FieldEncryptor(Options.Create(new EncryptionOptions { Key = _encryptionKey }));
        var options = new DbContextOptionsBuilder<AppDbContext>().UseSqlite(ConnectionString).Options;
        using var db = new AppDbContext(options, encryptor);
        db.Database.Migrate();
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseSetting("ConnectionStrings:Default", ConnectionString);
        builder.UseSetting("Jwt:SigningKey", Convert.ToBase64String(RandomNumberGenerator.GetBytes(48)));
        builder.UseSetting("Encryption:Key", _encryptionKey);
        builder.UseSetting("Admin:UserName", AdminUserName);
        builder.UseSetting("Admin:Password", AdminPassword);
        builder.UseSetting("Admin:TimeZone", "UTC");
        builder.UseSetting("RateLimits:Auth", "1000");
        builder.UseSetting("RateLimits:Session", "1000");
        builder.UseSetting("RateLimits:Write", "1000");
        builder.UseSetting("RateLimits:Read", "1000");
        builder.UseSetting("RateLimits:Admin", "1000");
    }

    public override async ValueTask DisposeAsync()
    {
        await base.DisposeAsync();
        SqliteConnection.ClearAllPools();
        File.Delete(_databasePath);
    }
}
