// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Security.Cryptography;
using System.Text;

namespace AnointedAutomation.Cryptography
{
    /// <summary>
    /// PBKDF2 from RFC 8018 with HMAC-SHA-256 and HMAC-SHA-512, wrapping the base class library implementation.
    /// </summary>
    /// <remarks>
    /// A caller handling a real password should use the <see cref="ReadOnlySpan{T}"/> overloads with a pinned buffer it
    /// zeroes itself. The <c>string</c> overloads stay for compatibility, but a string is immutable and the library
    /// cannot zero it.
    /// </remarks>
    public static class Pbkdf2
    {

        private const string AaDuplicateLiteral1 = "The iteration count must be at least one.";

        private const int MinimumSaltLength = 8;
        /// <summary>
        /// The iteration count used to derive a key from a recovery password with HMAC-SHA-512. It is above the OWASP
        /// 2023 minimum of 210000 iterations for that PRF.
        /// </summary>
        public const int RecoveryIterations = 600000;

        /// <summary>
        /// Derives key material with PBKDF2-HMAC-SHA-256.
        /// </summary>
        /// <param name="password">The password, encoded as UTF-8.</param>
        /// <param name="salt">The salt, at least 8 bytes long.</param>
        /// <param name="iterations">The iteration count, at least one.</param>
        /// <param name="output">The destination for the derived key material.</param>
        /// <remarks>
        /// A caller handling a real password should use the
        /// <see cref="DeriveSha256(ReadOnlySpan{byte}, ReadOnlySpan{byte}, int, Span{byte})"/> overload with a pinned
        /// buffer it zeroes itself, because a string cannot be zeroed.
        /// </remarks>
        /// <exception cref="ArgumentNullException">The password is null.</exception>
        /// <exception cref="ArgumentOutOfRangeException">The iteration count is below one.</exception>
        /// <exception cref="ArgumentException">The salt is shorter than 8 bytes.</exception>
        public static void DeriveSha256(string password, ReadOnlySpan<byte> salt, int iterations, Span<byte> output)
        {
            Derive(password, HashAlgorithmName.SHA256, salt, iterations, output);
        }

        /// <summary>
        /// Derives key material with PBKDF2-HMAC-SHA-256 from a password the caller holds as bytes, so the library
        /// never allocates a copy of it.
        /// </summary>
        /// <param name="password">The password bytes, normally its UTF-8 encoding. The library only reads them.</param>
        /// <param name="salt">The salt, at least 8 bytes long.</param>
        /// <param name="iterations">The iteration count, at least one.</param>
        /// <param name="output">The destination for the derived key material.</param>
        /// <exception cref="ArgumentOutOfRangeException">The iteration count is below one.</exception>
        /// <exception cref="ArgumentException">The salt is shorter than 8 bytes.</exception>
        public static void DeriveSha256(ReadOnlySpan<byte> password, ReadOnlySpan<byte> salt, int iterations, Span<byte> output)
        {
            ValidateSaltAndIterations(salt, iterations);
            DeriveSha256Raw(password, salt, iterations, output);
        }

        /// <summary>
        /// Derives key material with PBKDF2-HMAC-SHA-512.
        /// </summary>
        /// <param name="password">The password, encoded as UTF-8.</param>
        /// <param name="salt">The salt, at least 8 bytes long.</param>
        /// <param name="iterations">The iteration count, at least one.</param>
        /// <param name="output">The destination for the derived key material.</param>
        /// <remarks>
        /// A caller handling a real password should use the
        /// <see cref="DeriveSha512(ReadOnlySpan{byte}, ReadOnlySpan{byte}, int, Span{byte})"/> overload with a pinned
        /// buffer it zeroes itself, because a string cannot be zeroed.
        /// </remarks>
        /// <exception cref="ArgumentNullException">The password is null.</exception>
        /// <exception cref="ArgumentOutOfRangeException">The iteration count is below one.</exception>
        /// <exception cref="ArgumentException">The salt is shorter than 8 bytes.</exception>
        public static void DeriveSha512(string password, ReadOnlySpan<byte> salt, int iterations, Span<byte> output)
        {
            Derive(password, HashAlgorithmName.SHA512, salt, iterations, output);
        }

        /// <summary>
        /// Derives key material with PBKDF2-HMAC-SHA-512 from a password the caller holds as bytes, so the library
        /// never allocates a copy of it.
        /// </summary>
        /// <param name="password">The password bytes, normally its UTF-8 encoding. The library only reads them.</param>
        /// <param name="salt">The salt, at least 8 bytes long.</param>
        /// <param name="iterations">The iteration count, at least one.</param>
        /// <param name="output">The destination for the derived key material.</param>
        /// <exception cref="ArgumentOutOfRangeException">The iteration count is below one.</exception>
        /// <exception cref="ArgumentException">The salt is shorter than 8 bytes.</exception>
        public static void DeriveSha512(ReadOnlySpan<byte> password, ReadOnlySpan<byte> salt, int iterations, Span<byte> output)
        {
            ValidateSaltAndIterations(salt, iterations);
            DeriveSha512Raw(password, salt, iterations, output);
        }

        /// <summary>
        /// Derives key material from raw password bytes with PBKDF2-HMAC-SHA-256, without the public salt minimum. It
        /// exists so that a test vector whose password is not valid UTF-8, or whose salt is shorter than the public
        /// minimum, can still be checked against the primitive itself.
        /// </summary>
        /// <param name="password">The password bytes.</param>
        /// <param name="salt">The salt bytes.</param>
        /// <param name="iterations">The iteration count, at least one.</param>
        /// <param name="output">The destination for the derived key material.</param>
        /// <exception cref="ArgumentOutOfRangeException">The iteration count is below one.</exception>
        internal static void DeriveSha256Raw(ReadOnlySpan<byte> password, ReadOnlySpan<byte> salt, int iterations, Span<byte> output)
        {
            if (iterations < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(iterations), AaDuplicateLiteral1);
            }

            Rfc2898DeriveBytes.Pbkdf2(password, salt, output, iterations, HashAlgorithmName.SHA256);
        }

        /// <summary>
        /// Derives key material from raw password bytes with PBKDF2-HMAC-SHA-512, without the public salt minimum.
        /// </summary>
        /// <param name="password">The password bytes.</param>
        /// <param name="salt">The salt bytes.</param>
        /// <param name="iterations">The iteration count, at least one.</param>
        /// <param name="output">The destination for the derived key material.</param>
        /// <exception cref="ArgumentOutOfRangeException">The iteration count is below one.</exception>
        internal static void DeriveSha512Raw(ReadOnlySpan<byte> password, ReadOnlySpan<byte> salt, int iterations, Span<byte> output)
        {
            if (iterations < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(iterations), AaDuplicateLiteral1);
            }

            Rfc2898DeriveBytes.Pbkdf2(password, salt, output, iterations, HashAlgorithmName.SHA512);
        }

        /// <summary>
        /// Encodes a password as UTF-8 into a pinned buffer the caller must zero. It exists so the password based APIs
        /// share one encoding path and never leave a plaintext password on the heap.
        /// </summary>
        /// <param name="password">The password.</param>
        /// <returns>The UTF-8 bytes, pinned.</returns>
        /// <exception cref="ArgumentNullException">The password is null.</exception>
        internal static byte[] EncodeUtf8Password(string password)
        {
            ArgumentNullException.ThrowIfNull(password);
            int byteCount = Encoding.UTF8.GetByteCount(password);
            byte[] encoded = SecretBuffer.Allocate(byteCount);
            bool complete = false;
            try
            {
                int written = Encoding.UTF8.GetBytes(password, encoded);
                if (written != byteCount)
                {
                    throw new InvalidOperationException("The UTF-8 password encoding wrote an unexpected number of bytes.");
                }

                complete = true;
                return encoded;
            }
            finally
            {
                if (!complete)
                {
                    CryptographicOperations.ZeroMemory(encoded);
                }
            }
        }

        private static void Derive(string password, HashAlgorithmName algorithm, ReadOnlySpan<byte> salt, int iterations, Span<byte> output)
        {
            ArgumentNullException.ThrowIfNull(password);
            ValidateSaltAndIterations(salt, iterations);
            byte[] encoded = EncodeUtf8Password(password);
            try
            {
                if (algorithm == HashAlgorithmName.SHA512)
                {
                    DeriveSha512Raw(encoded, salt, iterations, output);
                }
                else
                {
                    DeriveSha256Raw(encoded, salt, iterations, output);
                }
            }
            finally
            {
                CryptographicOperations.ZeroMemory(encoded);
            }
        }

        private static void ValidateSaltAndIterations(ReadOnlySpan<byte> salt, int iterations)
        {
            if (iterations < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(iterations), AaDuplicateLiteral1);
            }

            if (salt.Length < MinimumSaltLength)
            {
                throw new ArgumentException("A PBKDF2 salt must be at least " + MinimumSaltLength.ToString(System.Globalization.CultureInfo.InvariantCulture) + " bytes long.", nameof(salt));
            }
        }
    }
}
