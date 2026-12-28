// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Buffers.Binary;
using System.Security.Cryptography;
using AnointedAutomation.Logging;

namespace AnointedAutomation.Cryptography
{
    /// <summary>
    /// AEAD_CHACHA20_POLY1305 from RFC 8439 section 2.8. Every encrypted Anointed Chat object is sealed with this
    /// type: the associated data is always the object's unencrypted header, so a relay that rewrites a header makes
    /// the tag fail.
    /// </summary>
    public static class ChaChaPolyAead
    {
        /// <summary>Key length in bytes.</summary>
        public const int ChaChaPolyAeadKeySize = 32;

        /// <summary>Nonce length in bytes.</summary>
        public const int ChaChaPolyAeadNonceSize = 12;

        /// <summary>Tag length in bytes.</summary>
        public const int ChaChaPolyAeadTagSize = 16;

        /// <summary>Largest plaintext this construction accepts, in bytes (2^32 - 1 blocks).</summary>
        public const long MaxPlaintextLength = (long)uint.MaxValue * ChaCha20.ChaCha20BlockSize;

        /// <summary>Encrypts and authenticates, returning the tag next to the ciphertext.</summary>
        /// <param name="key">32 byte key.</param>
        /// <param name="nonce">12 byte nonce, unique for the key.</param>
        /// <param name="plaintext">Bytes to encrypt.</param>
        /// <param name="associatedData">Header authenticated but not encrypted.</param>
        /// <param name="ciphertext">Receives the ciphertext; must be as long as the plaintext.</param>
        /// <param name="tag">Receives the 16 byte tag.</param>
        /// <exception cref="ArgumentException">A length is wrong or the plaintext is too long.</exception>
        public static void Encrypt(
            ReadOnlySpan<byte> key,
            ReadOnlySpan<byte> nonce,
            ReadOnlySpan<byte> plaintext,
            ReadOnlySpan<byte> associatedData,
            Span<byte> ciphertext,
            Span<byte> tag)
        {
            ValidateLengths(key, nonce);
            if (ciphertext.Length < plaintext.Length)
            {
                throw new ArgumentException("The ciphertext buffer must hold at least as many bytes as the plaintext.", nameof(ciphertext));
            }

            if (tag.Length < ChaChaPolyAeadTagSize)
            {
                throw new ArgumentException("The tag buffer must hold at least 16 bytes.", nameof(tag));
            }

            ChaCha20.ApplyKeystream(key, 1, nonce, plaintext, ciphertext);
            Span<byte> ciphertextView = ciphertext.Slice(0, plaintext.Length);
            ComputeTag(key, nonce, associatedData, ciphertextView, tag);
        }

        /// <summary>Checks the tag and decrypts, returning the plaintext.</summary>
        /// <param name="key">32 byte key.</param>
        /// <param name="nonce">12 byte nonce.</param>
        /// <param name="ciphertext">Ciphertext without its tag.</param>
        /// <param name="tag">16 byte tag.</param>
        /// <param name="associatedData">Header that was authenticated.</param>
        /// <returns>The plaintext.</returns>
        /// <exception cref="CryptographicException">The tag does not match.</exception>
        public static byte[] Open(
            ReadOnlySpan<byte> key,
            ReadOnlySpan<byte> nonce,
            ReadOnlySpan<byte> ciphertext,
            ReadOnlySpan<byte> tag,
            ReadOnlySpan<byte> associatedData)
        {
            ValidateLengths(key, nonce);
            if (tag.Length != ChaChaPolyAeadTagSize)
            {
                throw new CryptographicException("The authentication tag must be 16 bytes.");
            }

            Span<byte> expected = stackalloc byte[ChaChaPolyAeadTagSize];
            ComputeTag(key, nonce, associatedData, ciphertext, expected);
            bool matches = CryptoBytes.FixedTimeEquals(expected, tag);
            CryptoBytes.Zero(expected);
            if (!matches)
            {
                throw new CryptographicException("The authentication tag does not match.");
            }

            byte[] plaintext = new byte[ciphertext.Length];
            ChaCha20.ApplyKeystream(key, 1, nonce, ciphertext, plaintext);
            return plaintext;
        }

        /// <summary>Encrypts and authenticates, returning one array holding the ciphertext followed by the tag.</summary>
        /// <param name="key">32 byte key.</param>
        /// <param name="nonce">12 byte nonce, unique for the key.</param>
        /// <param name="plaintext">Bytes to encrypt.</param>
        /// <param name="associatedData">Header authenticated but not encrypted.</param>
        /// <returns>Ciphertext followed by the 16 byte tag.</returns>
        public static byte[] Seal(ReadOnlySpan<byte> key, ReadOnlySpan<byte> nonce, ReadOnlySpan<byte> plaintext, ReadOnlySpan<byte> associatedData)
        {
            byte[] output = new byte[plaintext.Length + ChaChaPolyAeadTagSize];
            Encrypt(key, nonce, plaintext, associatedData, output, output.AsSpan(plaintext.Length));
            return output;
        }

        /// <summary>Tries to check the tag and decrypt without throwing on a bad tag.</summary>
        /// <param name="key">32 byte key.</param>
        /// <param name="nonce">12 byte nonce.</param>
        /// <param name="ciphertext">Ciphertext without its tag.</param>
        /// <param name="tag">16 byte tag.</param>
        /// <param name="associatedData">Header that was authenticated.</param>
        /// <param name="plaintext">Receives the plaintext on success, otherwise an empty array.</param>
        /// <returns>True when the tag matched and the plaintext was produced.</returns>
        public static bool TryOpen(
            ReadOnlySpan<byte> key,
            ReadOnlySpan<byte> nonce,
            ReadOnlySpan<byte> ciphertext,
            ReadOnlySpan<byte> tag,
            ReadOnlySpan<byte> associatedData,
            out byte[] plaintext)
        {
            if (key.Length != ChaChaPolyAeadKeySize || nonce.Length != ChaChaPolyAeadNonceSize || tag.Length != ChaChaPolyAeadTagSize)
            {
                plaintext = Array.Empty<byte>();
                return false;
            }

            try
            {
                plaintext = Open(key, nonce, ciphertext, tag, associatedData);
                return true;
            }
            catch (CryptographicException ex)
            {
                LogMessage.Warning("ChaCha20-Poly1305 authentication failed.", ex);
                plaintext = Array.Empty<byte>();
                return false;
            }
        }

        private static void ComputeTag(
            ReadOnlySpan<byte> key,
            ReadOnlySpan<byte> nonce,
            ReadOnlySpan<byte> associatedData,
            ReadOnlySpan<byte> ciphertext,
            Span<byte> tag)
        {
            Span<byte> block = stackalloc byte[ChaCha20.ChaCha20BlockSize];
            ChaCha20.TransformBlock(key, 0, nonce, block);
            ReadOnlySpan<byte> oneTimeKey = block.Slice(0, Poly1305.Poly1305KeySize);

            int paddedAssociatedData = PaddedLength(associatedData.Length);
            int paddedCiphertext = PaddedLength(ciphertext.Length);
            byte[] mac = new byte[paddedAssociatedData + paddedCiphertext + 16];
            associatedData.CopyTo(mac);
            ciphertext.CopyTo(mac.AsSpan(paddedAssociatedData));
            BinaryPrimitives.WriteUInt64LittleEndian(mac.AsSpan(paddedAssociatedData + paddedCiphertext), (ulong)associatedData.Length);
            BinaryPrimitives.WriteUInt64LittleEndian(mac.AsSpan(paddedAssociatedData + paddedCiphertext + 8), (ulong)ciphertext.Length);

            try
            {
                Poly1305.Compute(oneTimeKey, mac, tag);
            }
            finally
            {
                CryptoBytes.Zero(block);
                CryptoBytes.Zero(mac);
            }
        }

        private static int PaddedLength(int length)
        {
            return (length + 15) & ~15;
        }

        private static void ValidateLengths(ReadOnlySpan<byte> key, ReadOnlySpan<byte> nonce)
        {
            if (key.Length != ChaChaPolyAeadKeySize)
            {
                throw new ArgumentException("The ChaCha20-Poly1305 key must be 32 bytes.", nameof(key));
            }

            if (nonce.Length != ChaChaPolyAeadNonceSize)
            {
                throw new ArgumentException("The ChaCha20-Poly1305 nonce must be 12 bytes.", nameof(nonce));
            }
        }
    }
}
