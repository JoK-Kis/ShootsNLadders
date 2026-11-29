using System.Security.Cryptography;
using Microsoft.Extensions.Options;

namespace ShootsNLadders.Infrastructure.Security;

public sealed class FieldEncryptor(IOptions<EncryptionOptions> options)
{
    public const int KeyLength = 32;
    private const byte Version = 1;
    private const int NonceLength = 12;
    private const int TagLength = 16;
    private const int HeaderLength = 1 + NonceLength + TagLength;

    private readonly byte[] _key = Convert.FromBase64String(options.Value.Key);

    public byte[] Encrypt(byte[] plaintext)
    {
        var output = new byte[HeaderLength + plaintext.Length];
        output[0] = Version;
        var nonce = output.AsSpan(1, NonceLength);
        var tag = output.AsSpan(1 + NonceLength, TagLength);
        RandomNumberGenerator.Fill(nonce);

        using var aes = new AesGcm(_key, TagLength);
        aes.Encrypt(nonce, plaintext, output.AsSpan(HeaderLength), tag);
        return output;
    }

    public byte[] Decrypt(byte[] stored)
    {
        if (stored.Length < HeaderLength || stored[0] != Version)
            throw new CryptographicException("Unknown encrypted value format.");

        var plaintext = new byte[stored.Length - HeaderLength];
        using var aes = new AesGcm(_key, TagLength);
        aes.Decrypt(
            stored.AsSpan(1, NonceLength),
            stored.AsSpan(HeaderLength),
            stored.AsSpan(1 + NonceLength, TagLength),
            plaintext);
        return plaintext;
    }
}
