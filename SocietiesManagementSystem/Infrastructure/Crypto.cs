using System;
using System.Security.Cryptography;
using System.Text;

namespace SocietiesManagementSystem.Infrastructure
{
    internal static class Crypto
    {
        // Hashes passwords before storing or comparing them with database values.
        public static string HashPassword(string password)
        {
            using (var sha = SHA256.Create())
            {
                var bytes = sha.ComputeHash(Encoding.UTF8.GetBytes(password ?? string.Empty));
                return BitConverter.ToString(bytes).Replace("-", string.Empty).ToLowerInvariant();
            }
        }
    }
}
