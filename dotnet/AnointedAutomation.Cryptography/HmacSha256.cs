// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Security.Cryptography;

namespace AnointedAutomation.Cryptography
{
    /// <summary>
    /// HMAC-SHA256 built from RFC 2104 section 2 over the platform SHA-256. Every keyed operation in this library
    /// (HKDF, channel key ratchets, franking tags, password based key derivation) goes through this one implementation.
    /// </summary>
    public static class HmacSha256
    {
        /// <summary>Length of an HMAC-SHA256 key or tag, in bytes.</summary>
        public const int TagSize = 32;

        /// <summary>SHA-256 block size, in bytes.</summary>
        public const int BlockSize = 64;

        /// <summary>Computes HMAC-SHA256 over <paramref name="data"/> with <paramref name="key"/>.</summary>
        /// <param name="key">Key of any length; keys longer than the block size are hashed first.</param>
        /// <param name="data">Message to authenticate.</param>
        /// <returns>The 32 byte tag.</returns>
        public static byte[] Compute(ReadOnlySpan<byte> key, ReadOnlySpan<byte> data)
        {
            byte[] tag = new byte[TagSize];
            Compute(key, data, tag);
            return tag;
        }

        /// <summary>Computes HMAC-SHA256 and writes it into <paramref name="destination"/>.</summary>
        /// <param name="key">Key of any length; keys longer than the block size are hashed first.</param>
        /// <param name="data">Message to authenticate.</param>
        /// <param name="destination">Receives the tag; must hold at least 32 bytes.</param>
        /// <exception cref="ArgumentException"><paramref name="destination"/> is shorter than 32 bytes.</exception>
        public static void Compute(ReadOnlySpan<byte> key, ReadOnlySpan<byte> data, Span<byte> destination)
        {
            if (destination.Length < TagSize)
            {
                throw new ArgumentException("The destination must hold at least 32 bytes.", nameof(destination));
            }

            Span<byte> keyBlock = stackalloc byte[BlockSize];
            keyBlock.Clear();
            Span<byte> innerPad = stackalloc byte[BlockSize];
            Span<byte> outerPad = stackalloc byte[BlockSize];
            Span<byte> innerHash = stackalloc byte[TagSize];

            if (key.Length > BlockSize)
            {
                SHA256.HashData(key, keyBlock);
            }
            else
            {
                key.CopyTo(keyBlock);
            }

            for (int i = 0; i < BlockSize; i++)
            {
                innerPad[i] = (byte)(keyBlock[i] ^ 0x36);
                outerPad[i] = (byte)(keyBlock[i] ^ 0x5c);
            }

            using (IncrementalHash inner = IncrementalHash.CreateHash(HashAlgorithmName.SHA256))
            {
                inner.AppendData(innerPad);
                inner.AppendData(data);
                inner.GetHashAndReset(innerHash);
            }

            using (IncrementalHash outer = IncrementalHash.CreateHash(HashAlgorithmName.SHA256))
            {
                outer.AppendData(outerPad);
                outer.AppendData(innerHash);
                outer.GetHashAndReset(destination.Slice(0, TagSize));
            }

            CryptoBytes.Zero(keyBlock);
            CryptoBytes.Zero(innerPad);
            CryptoBytes.Zero(outerPad);
            CryptoBytes.Zero(innerHash);
        }

        /// <summary>Checks an HMAC-SHA256 tag in constant time.</summary>
        /// <param name="key">Key that produced the tag.</param>
        /// <param name="data">Authenticated message.</param>
        /// <param name="tag">Tag to check.</param>
        /// <returns>True when the tag matches.</returns>
        public static bool Verify(ReadOnlySpan<byte> key, ReadOnlySpan<byte> data, ReadOnlySpan<byte> tag)
        {
            if (tag.Length != TagSize)
            {
                return false;
            }

            Span<byte> expected = stackalloc byte[TagSize];
            Compute(key, data, expected);
            bool matches = CryptoBytes.FixedTimeEquals(expected, tag);
            CryptoBytes.Zero(expected);
            return matches;
        }
    }
}
