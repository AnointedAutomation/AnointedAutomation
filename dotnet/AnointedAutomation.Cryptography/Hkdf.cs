// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Security.Cryptography;

namespace AnointedAutomation.Cryptography
{
    /// <summary>
    /// HKDF with HMAC-SHA-256 from RFC 5869, wrapping the base class library implementation.
    /// </summary>
    public static class Hkdf
    {
        /// <summary>
        /// Derives key material from input keying material. An empty salt is the RFC 5869 empty salt, which the
        /// standard treats as a string of HashLen zero bytes.
        /// </summary>
        /// <param name="ikm">The input keying material.</param>
        /// <param name="salt">The salt, or an empty span.</param>
        /// <param name="info">The context and application specific information, or an empty span.</param>
        /// <param name="output">The destination for the derived key material.</param>
        /// <exception cref="ArgumentException">The requested output is longer than 255 times the hash length.</exception>
        public static void DeriveSha256(ReadOnlySpan<byte> ikm, ReadOnlySpan<byte> salt, ReadOnlySpan<byte> info, Span<byte> output)
        {
            HKDF.DeriveKey(HashAlgorithmName.SHA256, ikm, output, salt, info);
        }
    }
}
