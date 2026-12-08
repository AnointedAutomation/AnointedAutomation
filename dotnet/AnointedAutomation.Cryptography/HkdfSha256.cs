// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;

namespace AnointedAutomation.Cryptography
{
    /// <summary>
    /// HKDF-SHA256 from RFC 5869. Extract and expand are separate so a caller can reuse one pseudo random key for
    /// several labelled subkeys; every Anointed Chat label is unique per purpose.
    /// </summary>
    public static class HkdfSha256
    {
        /// <summary>Length of the hash output and of an extracted pseudo random key, in bytes.</summary>
        public const int HashLength = 32;

        /// <summary>Largest output the expand step can produce, in bytes (255 times the hash length).</summary>
        public const int MaxOutputLength = 255 * HashLength;

        /// <summary>Extracts a pseudo random key from input key material (RFC 5869 section 2.2).</summary>
        /// <param name="salt">Optional salt; an empty salt uses a zero key of the hash length.</param>
        /// <param name="inputKeyMaterial">Input key material, which may be non-uniform.</param>
        /// <returns>The 32 byte pseudo random key.</returns>
        public static byte[] Extract(ReadOnlySpan<byte> salt, ReadOnlySpan<byte> inputKeyMaterial)
        {
            Span<byte> zeroSalt = stackalloc byte[HashLength];
            zeroSalt.Clear();
            ReadOnlySpan<byte> effectiveSalt = salt.Length == 0 ? zeroSalt : salt;
            return HmacSha256.Compute(effectiveSalt, inputKeyMaterial);
        }

        /// <summary>Expands a pseudo random key into output key material (RFC 5869 section 2.3).</summary>
        /// <param name="pseudoRandomKey">Key returned by <see cref="Extract"/>.</param>
        /// <param name="info">Context and purpose label; may be empty.</param>
        /// <param name="destination">Receives the output key material.</param>
        /// <exception cref="ArgumentOutOfRangeException">The requested length exceeds 8160 bytes.</exception>
        public static void Expand(ReadOnlySpan<byte> pseudoRandomKey, ReadOnlySpan<byte> info, Span<byte> destination)
        {
            if (destination.Length > MaxOutputLength)
            {
                throw new ArgumentOutOfRangeException(nameof(destination), "HKDF-SHA256 cannot expand beyond 8160 bytes.");
            }

            if (destination.Length == 0)
            {
                return;
            }

            Span<byte> previous = stackalloc byte[HashLength];
            previous.Clear();
            byte[] input = new byte[HashLength + info.Length + 1];
            Span<byte> block = stackalloc byte[HashLength];
            int offset = 0;
            byte counter = 1;
            bool first = true;

            while (offset < destination.Length)
            {
                // RFC 5869: T(0) is the empty string, so the first block starts directly with the info label.
                int infoOffset = first ? 0 : HashLength;
                if (!first)
                {
                    previous.CopyTo(input);
                }

                info.CopyTo(input.AsSpan(infoOffset));
                input[infoOffset + info.Length] = counter;

                HmacSha256.Compute(pseudoRandomKey, input.AsSpan(0, infoOffset + info.Length + 1), block);
                block.CopyTo(previous);
                first = false;

                int take = Math.Min(HashLength, destination.Length - offset);
                previous.Slice(0, take).CopyTo(destination.Slice(offset));
                offset += take;
                counter++;
            }

            CryptoBytes.Zero(previous);
            CryptoBytes.Zero(input);
        }

        /// <summary>Extracts and expands in one call (RFC 5869 section 2).</summary>
        /// <param name="salt">Optional salt; empty means a zero salt.</param>
        /// <param name="inputKeyMaterial">Input key material.</param>
        /// <param name="info">Context and purpose label; may be empty.</param>
        /// <param name="length">Number of bytes to produce, from 0 to 8160.</param>
        /// <returns>The output key material.</returns>
        /// <exception cref="ArgumentOutOfRangeException"><paramref name="length"/> is negative or above 8160.</exception>
        public static byte[] DeriveKey(ReadOnlySpan<byte> salt, ReadOnlySpan<byte> inputKeyMaterial, ReadOnlySpan<byte> info, int length)
        {
            if (length < 0 || length > MaxOutputLength)
            {
                throw new ArgumentOutOfRangeException(nameof(length), "HKDF-SHA256 output must be between 0 and 8160 bytes.");
            }

            byte[] pseudoRandomKey = Extract(salt, inputKeyMaterial);
            byte[] output = new byte[length];
            try
            {
                Expand(pseudoRandomKey, info, output);
            }
            finally
            {
                CryptoBytes.Zero(pseudoRandomKey);
            }

            return output;
        }
    }
}
