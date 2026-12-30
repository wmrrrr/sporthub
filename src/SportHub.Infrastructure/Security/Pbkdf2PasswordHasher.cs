using System.Security.Cryptography;
using SportHub.Application.Abstractions;

namespace SportHub.Infrastructure.Security;

/// <summary>Зберігає пароль як «сіль.хеш» (PBKDF2, SHA-256).</summary>
public class Pbkdf2PasswordHasher : IPasswordHasher
{
    private const int Iterations = 600_000;

    public string Hash(string password)
    {
        var salt = RandomNumberGenerator.GetBytes(16);
        return $"{Convert.ToBase64String(salt)}.{Convert.ToBase64String(Derive(password, salt))}";
    }

    public bool Verify(string password, string hash)
    {
        var parts = hash.Split('.');
        return parts.Length == 2 && CryptographicOperations.FixedTimeEquals(
            Convert.FromBase64String(parts[1]), Derive(password, Convert.FromBase64String(parts[0])));
    }

    private static byte[] Derive(string password, byte[] salt) =>
        Rfc2898DeriveBytes.Pbkdf2(password, salt, Iterations, HashAlgorithmName.SHA256, 32);
}
