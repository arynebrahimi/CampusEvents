using CampusEvents.Application;
using System;
using System.Security.Cryptography;

namespace CampusEvents.Infrastructure
{
    public sealed class Passwords : IPasswords
    {
        private const int Iterations = 600000;
        private const string Prefix = "pbkdf2-sha256$600000$";

        public string Hash(string password)
        {
            byte[] salt = new byte[16];
            using (var rng = RandomNumberGenerator.Create()) rng.GetBytes(salt);
            return Prefix + Convert.ToBase64String(salt) + "$" + Convert.ToBase64String(Derive(password, salt));
        }

        public bool Verify(string password, string encoded)
        {
            if (encoded == null || !encoded.StartsWith(Prefix, StringComparison.Ordinal)) return false;
            var parts = encoded.Substring(Prefix.Length).Split('$');
            if (parts.Length != 2) return false;
            try
            {
                var salt = Convert.FromBase64String(parts[0]);
                var expected = Convert.FromBase64String(parts[1]);
                if (salt.Length != 16 || expected.Length != 32) return false;
                var actual = Derive(password, salt);
                int difference = 0;
                for (int i = 0; i < actual.Length; i++) difference |= actual[i] ^ expected[i];
                return difference == 0;
            }
            catch (FormatException) { return false; }
        }

        private static byte[] Derive(string password, byte[] salt)
        {
            using (var kdf = new Rfc2898DeriveBytes(password, salt, Iterations, HashAlgorithmName.SHA256))
                return kdf.GetBytes(32);
        }
    }
}
