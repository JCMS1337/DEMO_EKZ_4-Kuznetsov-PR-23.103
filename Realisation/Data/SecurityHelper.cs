using System;
using System.Security.Cryptography;
using System.Text;

namespace Realisation.Data
{
    public static class SecurityHelper
    {
        public static string ComputeSha256(string input)
        {
            if (input == null)
            {
                return string.Empty;
            }
            using (SHA256 sha256 = SHA256.Create())
            {
                byte[] bytes = Encoding.UTF8.GetBytes(input);
                byte[] hash = sha256.ComputeHash(bytes);
                StringBuilder builder = new StringBuilder(hash.Length * 2);
                for (int i = 0; i < hash.Length; i++)
                {
                    builder.Append(hash[i].ToString("X2"));
                }
                return builder.ToString();
            }
        }

        public static bool VerifyPassword(string plainPassword, string storedHashOrPassword)
        {
            if (string.IsNullOrEmpty(plainPassword) || string.IsNullOrEmpty(storedHashOrPassword))
            {
                return false;
            }
            string computedHash = ComputeSha256(plainPassword);
            if (string.Equals(computedHash, storedHashOrPassword, StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
            // Поддержка прямого сравнения на случай ручного добавления тестовых записей в БД
            return string.Equals(plainPassword, storedHashOrPassword, StringComparison.Ordinal);
        }
    }
}
