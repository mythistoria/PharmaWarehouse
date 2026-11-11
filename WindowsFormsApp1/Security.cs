using System;
using System.Security.Cryptography;
using System.Text;

namespace WindowsFormsApp1
{
    /// <summary>Хэширование паролей: SHA-256 + случайная соль для каждого пользователя.</summary>
    public static class Security
    {
        public static string NewSalt()
        {
            byte[] bytes = new byte[16];
            using (RandomNumberGenerator rng = RandomNumberGenerator.Create())
            {
                rng.GetBytes(bytes);
            }
            return Convert.ToBase64String(bytes);
        }

        public static string Hash(string password, string salt)
        {
            using (SHA256 sha = SHA256.Create())
            {
                byte[] data = Encoding.UTF8.GetBytes(salt + password);
                return Convert.ToBase64String(sha.ComputeHash(data));
            }
        }

        public static bool Verify(string password, string salt, string expectedHash)
        {
            string actual = Hash(password, salt);
            if (actual.Length != expectedHash.Length) return false;
            int diff = 0;
            for (int i = 0; i < actual.Length; i++)
                diff |= actual[i] ^ expectedHash[i];
            return diff == 0;
        }
    }
}
