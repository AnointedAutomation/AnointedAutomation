// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Security.Cryptography;
using System.Text;

namespace AnointedAutomation.AiUseGuard
{
    /// <summary>
    /// Hashes a detected value with the caller's salt, so an audit entry can prove which value was removed without
    /// holding it. The same value and salt give the same hash; a different salt gives a different one.
    /// </summary>
    internal static class ValueHasher
    {
        /// <summary>Hashes one value.</summary>
        /// <param name="salt">The secret salt. Not null or blank.</param>
        /// <param name="value">The value to hash. Not null or empty.</param>
        /// <returns>The SHA-256 hash of the salt and the value, lower-case hex.</returns>
        /// <exception cref="ArgumentException">The salt or the value is blank.</exception>
        internal static string Hash(string salt, string value)
        {
            if (string.IsNullOrWhiteSpace(salt))
            {
                throw new ArgumentException("A hash needs its salt.", nameof(salt));
            }
            if (string.IsNullOrEmpty(value))
            {
                throw new ArgumentException("A hash needs the value.", nameof(value));
            }

            byte[] bytes = Encoding.UTF8.GetBytes(salt + "\n" + value);
            return Convert.ToHexString(SHA256.HashData(bytes)).ToLowerInvariant();
        }
    }
}
