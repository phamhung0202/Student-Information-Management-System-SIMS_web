using System.Security.Cryptography;
using Microsoft.AspNetCore.Cryptography.KeyDerivation;
using SIMS.Application.Interfaces;
using SIMS.Core.Entities;

namespace SIMS.Application.Services;

/// <summary>
/// Implements industry-standard PBKDF2 password hashing (HMAC-SHA256 with cryptographically random salt).
/// </summary>
public class PasswordHasherService : IPasswordHasherService
{
    private const int SaltSize = 16; // 128 bit
    private const int HashSize = 32; // 256 bit
    private const int Iterations = 100000; // PBKDF2 iterations

    public string HashPassword(UserAccount user, string password)
    {
        if (string.IsNullOrWhiteSpace(password))
            throw new ArgumentException("Password is required.", nameof(password));

        byte[] salt = RandomNumberGenerator.GetBytes(SaltSize);
        byte[] hash = KeyDerivation.Pbkdf2(
            password: password,
            salt: salt,
            prf: KeyDerivationPrf.HMACSHA256,
            iterationCount: Iterations,
            numBytesRequested: HashSize);

        byte[] combinedBytes = new byte[SaltSize + HashSize];
        Array.Copy(salt, 0, combinedBytes, 0, SaltSize);
        Array.Copy(hash, 0, combinedBytes, SaltSize, HashSize);

        return Convert.ToBase64String(combinedBytes);
    }

    public bool VerifyPassword(UserAccount user, string hashedPassword, string providedPassword)
    {
        if (string.IsNullOrWhiteSpace(hashedPassword) || string.IsNullOrWhiteSpace(providedPassword))
            return false;

        try
        {
            byte[] combinedBytes = Convert.FromBase64String(hashedPassword);
            if (combinedBytes.Length != SaltSize + HashSize)
                return false;

            byte[] salt = new byte[SaltSize];
            Array.Copy(combinedBytes, 0, salt, 0, SaltSize);

            byte[] actualHash = new byte[HashSize];
            Array.Copy(combinedBytes, SaltSize, actualHash, 0, HashSize);

            byte[] expectedHash = KeyDerivation.Pbkdf2(
                password: providedPassword,
                salt: salt,
                prf: KeyDerivationPrf.HMACSHA256,
                iterationCount: Iterations,
                numBytesRequested: HashSize);

            return CryptographicOperations.FixedTimeEquals(actualHash, expectedHash);
        }
        catch
        {
            return false;
        }
    }
}
