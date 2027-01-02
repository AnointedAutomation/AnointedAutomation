// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Buffers.Binary;
using System.Security.Cryptography;
using System.Text;

namespace AnointedAutomation.Algorithms.Hashing
{
    /// <summary>
    /// Puts the same key in the same bucket every run: percentage rollouts, A/B splits, sharding.
    /// </summary>
    public static class StableBucket
    {
        /// <summary>
        /// Computes a stable bucket for a flag and subject key.
        /// </summary>
        /// <param name="salt">The flag identifier, for example <c>flag-a</c>.</param>
        /// <param name="key">The subject key, for example <c>user-1</c>.</param>
        /// <param name="buckets">The number of buckets, between 1 and 1 000 000.</param>
        /// <returns>An integer in <c>[0, buckets)</c>.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="salt"/> or <paramref name="key"/> is null.</exception>
        /// <exception cref="ArgumentException"><paramref name="salt"/> or <paramref name="key"/> is empty or whitespace.</exception>
        /// <exception cref="ArgumentOutOfRangeException"><paramref name="buckets"/> is below 1 or above 1 000 000.</exception>
        /// <example>stable-bucket flag-a user-1 10000 =&gt; 2198</example>
        [Algorithm(
            "stable-bucket",
            "Put the same key in the same bucket every run: percentage rollouts, A/B splits, sharding.",
            "salt (string), key (string), buckets (int 1..1000000)",
            "int in [0, buckets)",
            "stable-bucket flag-a user-1 10000 => 2198")]
        public static int Bucket(string salt, string key, int buckets)
        {
            if (salt == null)
            {
                throw new ArgumentNullException(nameof(salt));
            }

            if (key == null)
            {
                throw new ArgumentNullException(nameof(key));
            }

            if (string.IsNullOrWhiteSpace(salt))
            {
                throw new ArgumentException("The salt must not be empty or whitespace.", nameof(salt));
            }

            if (string.IsNullOrWhiteSpace(key))
            {
                throw new ArgumentException("The key must not be empty or whitespace.", nameof(key));
            }

            if (buckets < 1 || buckets > 1000000)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(buckets),
                    buckets,
                    "The number of buckets must be between 1 and 1 000 000.");
            }

            string input = salt + "\n" + key;
            byte[] hash = SHA256.HashData(Encoding.UTF8.GetBytes(input));
            ulong value = BinaryPrimitives.ReadUInt64BigEndian(hash);
            return (int)(value % (ulong)buckets);
        }
    }
}
