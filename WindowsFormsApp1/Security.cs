using System;
using System.Security.Cryptography;
using System.Text;

namespace WindowsFormsApp1
{
    /// <summary>Хэширование паролей с PBKDF2; поддерживает проверку ранее сохранённых SHA-256 хэшей.</summary>
    public static class Security
    {
        private const string Pbkdf2SaltPrefix = "PBKDF2-SHA256$";
        private const int Pbkdf2Iterations = 150000;
        private const int SaltSize = 16;
        private const int HashSize = 32;

        /// <summary>Создаёт случайную соль для нового пароля.</summary>
        public static string NewSalt()
        {
            byte[] salt = new byte[SaltSize];
            using (RandomNumberGenerator rng = RandomNumberGenerator.Create())
                rng.GetBytes(salt);
            return Pbkdf2SaltPrefix + Convert.ToBase64String(salt);
        }

        /// <summary>Вычисляет хэш пароля; формат соли определяет используемый алгоритм.</summary>
        public static string Hash(string password, string salt)
        {
            if (password == null) throw new ArgumentNullException("password");
            if (salt == null) throw new ArgumentNullException("salt");

            if (salt.StartsWith(Pbkdf2SaltPrefix, StringComparison.Ordinal))
            {
                byte[] saltBytes;
                try
                {
                    saltBytes = Convert.FromBase64String(salt.Substring(Pbkdf2SaltPrefix.Length));
                }
                catch (FormatException exception)
                {
                    throw new ArgumentException("Соль пароля имеет неверный формат.", "salt", exception);
                }
                if (saltBytes.Length != SaltSize)
                    throw new ArgumentException("Соль пароля имеет неверный размер.", "salt");

                using (Rfc2898DeriveBytes deriveBytes = new Rfc2898DeriveBytes(
                    password, saltBytes, Pbkdf2Iterations, HashAlgorithmName.SHA256))
                    return Convert.ToBase64String(deriveBytes.GetBytes(HashSize));
            }

            using (SHA256 sha = SHA256.Create())
            {
                byte[] data = Encoding.UTF8.GetBytes(salt + password);
                return Convert.ToBase64String(sha.ComputeHash(data));
            }
        }

        /// <summary>Проверяет пароль по сохранённой соли и хэшу.</summary>
        public static bool Verify(string password, string salt, string expectedHash)
        {
            if (password == null || salt == null || expectedHash == null) return false;
            string actual = Hash(password, salt);
            if (actual.Length != expectedHash.Length) return false;
            int difference = 0;
            for (int i = 0; i < actual.Length; i++)
                difference |= actual[i] ^ expectedHash[i];
            return difference == 0;
        }
    }
}
