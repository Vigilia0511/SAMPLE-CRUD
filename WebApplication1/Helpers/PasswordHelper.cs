using System;
using System.Security.Cryptography;

namespace WebApplication1.Helpers
{
    public static class PasswordHelper
    {
        // Creates a salt and hash for the supplied password (PBKDF2).
        // Outputs base64 strings suitable for NVARCHAR storage.
        public static void CreatePasswordHash(string password, out string hashBase64, out string saltBase64)
        {
            var salt = new byte[16];
            RandomNumberGenerator.Fill(salt);

            using var derive = new Rfc2898DeriveBytes(password, salt, 100_000, HashAlgorithmName.SHA256);
            var hash = derive.GetBytes(32);

            hashBase64 = Convert.ToBase64String(hash);
            saltBase64 = Convert.ToBase64String(salt);
        }

        public static bool VerifyPassword(string password, string hashBase64, string saltBase64)
        {
            // Basic guards
            if (string.IsNullOrWhiteSpace(hashBase64) || string.IsNullOrWhiteSpace(saltBase64) || password is null)
            {
                return false;
            }

            // Remove common whitespace/newlines that may have been introduced by storage/transmission
            hashBase64 = hashBase64.Replace("\r", "").Replace("\n", "").Trim();
            saltBase64 = saltBase64.Replace("\r", "").Replace("\n", "").Trim();

            byte[] salt;
            byte[] expected;
            try
            {
                salt = Convert.FromBase64String(saltBase64);
                expected = Convert.FromBase64String(hashBase64);
            }
            catch (FormatException)
            {
                // Log the issue in real app; treat as authentication failure
                return false;
            }

            using var derive = new Rfc2898DeriveBytes(password, salt, 100_000, HashAlgorithmName.SHA256);
            var hash = derive.GetBytes(32);
            return CryptographicOperations.FixedTimeEquals(hash, expected);
        }
    }
}