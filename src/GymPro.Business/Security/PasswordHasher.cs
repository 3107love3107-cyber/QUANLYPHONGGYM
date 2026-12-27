using System.Security.Cryptography;
using System.Text;

namespace GymPro.Business.Security;

/// <summary>
/// Băm & kiểm tra mật khẩu:
/// - Mật khẩu mới: PBKDF2-HMAC-SHA256 (100.000 vòng, salt ngẫu nhiên 16 byte) — định dạng <c>PBKDF2$iterations$saltBase64$hashBase64</c>.
/// - Mật khẩu cũ (dữ liệu seed): hash SHA-256 không salt vẫn xác thực được và được tự nâng cấp lên PBKDF2 sau lần đăng nhập thành công.
/// </summary>
public static class PasswordHasher
{
    public const int DefaultIterations = 100_000;
    private const int SaltSize = 16;
    private const int KeySize = 32;
    private const string Prefix = "PBKDF2$";

    public static string Hash(string password)
    {
        var salt = RandomNumberGenerator.GetBytes(SaltSize);
        var key = Rfc2898DeriveBytes.Pbkdf2(password, salt, DefaultIterations, HashAlgorithmName.SHA256, KeySize);
        return $"{Prefix}{DefaultIterations}${Convert.ToBase64String(salt)}${Convert.ToBase64String(key)}";
    }

    public static bool Verify(string? password, string? storedHash)
    {
        if (string.IsNullOrEmpty(password) || string.IsNullOrWhiteSpace(storedHash)) return false;
        return storedHash.StartsWith(Prefix, StringComparison.Ordinal)
            ? VerifyPbkdf2(password, storedHash)
            : VerifyLegacySha256(password, storedHash);
    }

    /// <summary>True nếu hash đang ở định dạng SHA-256 không salt cũ (cần nâng cấp lên PBKDF2).</summary>
    public static bool IsLegacyHash(string? storedHash) =>
        !string.IsNullOrWhiteSpace(storedHash) && !storedHash.StartsWith(Prefix, StringComparison.Ordinal);

    /// <summary>Hash SHA-256 hex thường không salt — chỉ dùng để tương thích dữ liệu cũ (seed) và kiểm thử.</summary>
    public static string HashLegacySha256(string password)
    {
        var bytes = SHA256.HashData(Encoding.UTF8.GetBytes(password));
        return Convert.ToHexString(bytes).ToLowerInvariant();
    }

    private static bool VerifyPbkdf2(string password, string storedHash)
    {
        var parts = storedHash.Split('$');
        if (parts.Length != 4 || !int.TryParse(parts[1], out var iterations) || iterations is < 1000 or > 1_000_000)
            return false;

        try
        {
            var salt = Convert.FromBase64String(parts[2]);
            var expected = Convert.FromBase64String(parts[3]);
            if (salt.Length == 0 || expected.Length == 0) return false;
            var actual = Rfc2898DeriveBytes.Pbkdf2(password, salt, iterations, HashAlgorithmName.SHA256, expected.Length);
            return CryptographicOperations.FixedTimeEquals(actual, expected);
        }
        catch (FormatException)
        {
            return false;
        }
    }

    private static bool VerifyLegacySha256(string password, string storedHash)
    {
        var computed = Encoding.UTF8.GetBytes(HashLegacySha256(password));
        var stored = Encoding.UTF8.GetBytes(storedHash.Trim().ToLowerInvariant());
        return computed.Length == stored.Length && CryptographicOperations.FixedTimeEquals(computed, stored);
    }
}
