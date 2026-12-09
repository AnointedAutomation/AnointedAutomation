// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Security.Cryptography;
using System.Text;

namespace AnointedAutomation.Cryptography
{
    /// <summary>
    /// PBKDF2 from RFC 8018 with HMAC-SHA-256 and HMAC-SHA-512, wrapping the base class library implementation.
    /// </summary>
    public static class Pbkdf2
    {
        /// <summary>
        /// The iteration count used to derive a key from a recovery password with HMAC-SHA-512. It is above the OWASP
        /// 2023 minimum of 210000 iterations for that PRF.
        /// </summary>
        public const int RecoveryIterations = 600000;

        private const int MinimumSaltLength = 8;

        /// <summary>
        /// Derives key material with PBKDF2-HMAC-SHA-256.
        /// </summary>
        /// <param name="password">The password, encoded as UTF-8.</param>
        /// <param name="salt">The salt, at least 8 bytes long.</param>
        /// <param name="iterations">The iteration count, at least one.</param>
        /// <param name="output">The destination for the derived key material.</param>
        /// <exception cref="ArgumentNullException">The password is null.</exception>
        /// <exception cref="ArgumentOutOfRangeException">The iteration count is below one.</exception>
        /// <exception cref="ArgumentException">The salt is shorter than 8 bytes.</exception>
        public static void DeriveSha256(string password, ReadOnlySpan<byte> salt, int iterations, Span<byte> output)
        {
            Derive(password, HashAlgorithmName.SHA256, salt, iterations, output);
        }

        /// <summary>
        /// Derives key material with PBKDF2-HMAC-SHA-512.
        /// </summary>
        /// <param name="password">The password, encoded as UTF-8.</param>
        /// <param name="salt">The salt, at least 8 bytes long.</param>
        /// <param name="iterations">The iteration count, at least one.</param>
        /// <param name="output">The destination for the derived key material.</param>
        /// <exception cref="ArgumentNullException">The password is null.</exception>
        /// <exception cref="ArgumentOutOfRangeException">The iteration count is below one.</exception>
        /// <exception cref="ArgumentException">The salt is shorter than 8 bytes.</exception>
        public static void DeriveSha512(string password, ReadOnlySpan<byte> salt, int iterations, Span<byte> output)
        {
            Derive(password, HashAlgorithmName.SHA512, salt, iterations, output);
        }

        /// <summary>
        /// Derives key material from raw password bytes with PBKDF2-HMAC-SHA-256. This overload exists so that a test
        /// vector whose password is not valid UTF-8 can still be checked against the primitive itself.
        /// </summary>
        /// <param name="password">The password bytes.</param>
        /// <param name="salt">The salt bytes.</param>
        /// <param name="iterations">The iteration count, at least one.</param>
        /// <param name="output">The destination for the derived key material.</param>
        /// <exception cref="ArgumentOutOfRangeException">The iteration count is below one.</exception>
        internal static void DeriveSha256(ReadOnlySpan<byte> password, ReadOnlySpan<byte> salt, int iterations, Span<byte> output)
        {
            if (iterations < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(iterations), "The iteration count must be at least one.");
            }

            Rfc2898DeriveBytes.Pbkdf2(password, salt, output, iterations, HashAlgorithmName.SHA256);
        }

        /// <summary>
        /// Derives key material from raw password bytes with PBKDF2-HMAC-SHA-512.
        /// </summary>
        /// <param name="password">The password bytes.</param>
        /// <param name="salt">The salt bytes.</param>
        /// <param name="iterations">The iteration count, at least one.</param>
        /// <param name="output">The destination for the derived key material.</param>
        /// <exception cref="ArgumentOutOfRangeException">The iteration count is below one.</exception>
        internal static void DeriveSha512(ReadOnlySpan<byte> password, ReadOnlySpan<byte> salt, int iterations, Span<byte> output)
        {
            if (iterations < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(iterations), "The iteration count must be at least one.");
            }

            Rfc2898DeriveBytes.Pbkdf2(password, salt, output, iterations, HashAlgorithmName.SHA512);
        }

        private static void Derive(string password, HashAlgorithmName algorithm, ReadOnlySpan<byte> salt, int iterations, Span<byte> output)
        {
            ArgumentNullException.ThrowIfNull(password);
            if (iterations < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(iterations), "The iteration count must be at least one.");
            }

            if (salt.Length < MinimumSaltLength)
            {
                throw new ArgumentException("A PBKDF2 salt must be at least " + MinimumSaltLength.ToString(System.Globalization.CultureInfo.InvariantCulture) + " bytes long.", nameof(salt));
            }

            int byteCount = Encoding.UTF8.GetByteCount(password);
            byte[] encoded = GC.AllocateUninitializedArray<byte>(byteCount, pinned: true);
            try
            {
                int written = Encoding.UTF8.GetBytes(password, encoded);
                if (written != byteCount)
                {
                    throw new InvalidOperationException("The UTF-8 password encoding wrote an unexpected number of bytes.");
                }

                if (algorithm == HashAlgorithmName.SHA512)
                {
                    DeriveSha512(encoded, salt, iterations, output);
                }
                else
                {
                    DeriveSha256(encoded, salt, iterations, output);
                }
            }
            finally
            {
                CryptographicOperations.ZeroMemory(encoded);
            }
        }
    }
}
