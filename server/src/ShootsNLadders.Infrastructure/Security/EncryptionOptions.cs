using System.ComponentModel.DataAnnotations;

namespace ShootsNLadders.Infrastructure.Security;

public sealed class EncryptionOptions
{
    public const string SectionName = "Encryption";

    [Required]
    public string Key { get; init; } = "";

    public static bool IsValidKey(string key)
    {
        var bytes = new byte[FieldEncryptor.KeyLength];
        return Convert.TryFromBase64String(key, bytes, out var written) && written == FieldEncryptor.KeyLength;
    }
}
