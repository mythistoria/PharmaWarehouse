using System;
using System.Security.Cryptography;
using PharmaWarehouse.Application.Users;

namespace PharmaWarehouse.Infrastructure.Access.Security
{
    /// <summary>Хеширует и проверяет пароли через PBKDF2-SHA256.</summary>
    public sealed class Pbkdf2PasswordHasher : IPasswordHasher
    {
        private const string Pbkdf2SaltPrefix = "PBKDF2-SHA256$";
        private const int Pbkdf2Iterations = 150000;
        private const int SaltSize = 16;
        private const int HashSize = 32;

        public string CreateSalt()
        {
            byte[] salt = new byte[SaltSize];
            using (RandomNumberGenerator rng = RandomNumberGenerator.Create())
                rng.GetBytes(salt);
            return Pbkdf2SaltPrefix + Convert.ToBase64String(salt);
        }

        public string Hash(string password, string salt)
        {
            if (password == null) throw new ArgumentNullException("password");
            if (salt == null) throw new ArgumentNullException("salt");
            if (!salt.StartsWith(Pbkdf2SaltPrefix, StringComparison.Ordinal))
                throw new ArgumentException("Соль пароля имеет неверный формат.", "salt");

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

        public bool Verify(string password, string salt, string expectedHash)
        {
            if (password == null || salt == null || expectedHash == null) return false;
            if (!salt.StartsWith(Pbkdf2SaltPrefix, StringComparison.Ordinal)) return false;
            string actual = Hash(password, salt);
            if (actual.Length != expectedHash.Length) return false;
            int difference = 0;
            for (int i = 0; i < actual.Length; i++)
                difference |= actual[i] ^ expectedHash[i];
            return difference == 0;
        }
    }
}
