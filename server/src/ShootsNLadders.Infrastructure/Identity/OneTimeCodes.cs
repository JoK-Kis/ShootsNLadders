using System.Security.Cryptography;
using System.Text;

namespace ShootsNLadders.Infrastructure.Identity;

public static class OneTimeCodes
{
    private const string Alphabet = "23456789ABCDEFGHJKLMNPQRSTUVWXYZ";
    private const int Length = 12;

    public static string Generate()
    {
        var chars = RandomNumberGenerator.GetItems<char>(Alphabet, Length);
        return $"{new string(chars, 0, 4)}-{new string(chars, 4, 4)}-{new string(chars, 8, 4)}";
    }

    public static byte[] Hash(string code)
        => SHA256.HashData(Encoding.UTF8.GetBytes(Normalize(code)));

    private static string Normalize(string code)
        => code.Replace("-", "").Replace(" ", "").ToUpperInvariant();
}
