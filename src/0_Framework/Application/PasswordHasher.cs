using System;
using System.Linq;
using System.Security.Cryptography;
using Microsoft.Extensions.Options;

namespace _0_Framework.Application
{
    public class PasswordHasher : IPasswordHasher
    {
        private const int SaltSize = 16; // 128 bit 
        private const int KeySize = 32; // 256 bit

        public PasswordHasher(IOptions<HashingOptions> options)
        {
            Options = options.Value;
        }

        private HashingOptions Options { get; }

        public string Hash(string password)
        {
            using var algorithm = new Rfc2898DeriveBytes(password, SaltSize, Options.Iterations, HashAlgorithmName.SHA256);
            var key = Convert.ToBase64String(algorithm.GetBytes(KeySize));
            var salt = Convert.ToBase64String(algorithm.Salt);

            return $"{Options.Iterations}.{salt}.{key}";
        }

        public (bool Verified, bool NeedsUpgrade) Check(string hash, string password)
        {
            if (string.IsNullOrEmpty(hash) || password is null)
                return (false, false);

            try
            {
                var parts = hash.Split('.', 3);
                if (parts.Length != 3 ||
                    !int.TryParse(parts[0], out var iterations) ||
                    iterations <= 0)
                    return (false, false);

                var salt = Convert.FromBase64String(parts[1]);
                var key = Convert.FromBase64String(parts[2]);
                if (salt.Length != SaltSize || key.Length != KeySize)
                    return (false, false);

                var needsUpgrade = iterations < Options.Iterations;
                using var algorithm = new Rfc2898DeriveBytes(password, salt, iterations, HashAlgorithmName.SHA256);
                var keyToCheck = algorithm.GetBytes(KeySize);

                var verified = CryptographicOperations.FixedTimeEquals(keyToCheck, key);
                return (verified, needsUpgrade);
            }
            catch (FormatException)
            {
                return (false, false);
            }
            catch (ArgumentException)
            {
                return (false, false);
            }
        }
    }
}