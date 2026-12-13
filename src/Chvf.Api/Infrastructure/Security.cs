using System.Security.Cryptography;
using System.Text;

namespace Chvf.Api.Infrastructure;

public static class Security
{
    public static string HashPassword(string password)
    {
        var salt = RandomNumberGenerator.GetBytes(16);
        var hash = Rfc2898DeriveBytes.Pbkdf2(password, salt, 100_000, HashAlgorithmName.SHA256, 32);
        return $"pbkdf2${Convert.ToBase64String(salt)}${Convert.ToBase64String(hash)}";
    }

    public static bool VerifyPassword(string password, string stored)
    {
        var parts = stored.Split('$');
        if (parts.Length != 3 || parts[0] != "pbkdf2") return false;
        var salt = Convert.FromBase64String(parts[1]);
        var expected = Convert.FromBase64String(parts[2]);
        var actual = Rfc2898DeriveBytes.Pbkdf2(password, salt, 100_000, HashAlgorithmName.SHA256, 32);
        return CryptographicOperations.FixedTimeEquals(actual, expected);
    }

    public static string NewToken() => Convert.ToHexString(RandomNumberGenerator.GetBytes(32)).ToLowerInvariant();

    public static string Clean(string? s, int max = 2000)
    {
        var v = (s ?? "").Trim();
        return v.Length <= max ? v : v[..max];
    }

    public static bool IsEmail(string? s)
    {
        if (string.IsNullOrWhiteSpace(s)) return false;
        try { var a = new System.Net.Mail.MailAddress(s); return a.Address == s.Trim(); }
        catch { return false; }
    }
}

public record AuthUser(int Id, string Name, string Email, string Role);
