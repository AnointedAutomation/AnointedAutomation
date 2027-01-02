// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Security.Cryptography;
using AnointedAutomation.Logging;

using static AnointedAutomation.Cryptography.AesGcm256;

namespace AnointedAutomation.Cryptography
{
    /// <summary>
    /// Seals an arbitrary blob with AES-256-GCM under a raw key: a random nonce, the ciphertext and the tag.
    /// </summary>
    public static class BlobCrypto
    {
        /// <summary>
        /// The largest blob that can be sealed, so the sealed length stays below <see cref="int.MaxValue"/>.
        /// </summary>
        public const int MaximumBlobLength = int.MaxValue - 64;

        /// <summary>
        /// The nonce length in bytes at the start of a sealed blob.
        /// </summary>
        public const int SealedNonceLength = NonceLength;

        /// <summary>
        /// The overhead in bytes that sealing adds to a blob: the nonce and the tag.
        /// </summary>
        public const int SealedOverhead = NonceLength + TagLength;

        /// <summary>
        /// Generates a fresh random 32 byte blob key.
        /// </summary>
        /// <returns>The key.</returns>
        public static byte[] GenerateKey()
        {
            byte[] key = SecretBuffer.Allocate(AesGcm256.KeyLength);
            bool generated = false;
            try
            {
                RandomNumberGenerator.Fill(key);
                generated = true;
                return key;
            }
            finally
            {
                // Zero the key when generation failed; the exception itself propagates to the caller, which owns its report.
                if (!generated)
                {
                    CryptographicOperations.ZeroMemory(key);
                }
            }
        }

        /// <summary>
        /// Seals a blob: ciphertext and tag, prefixed by a random nonce.
        /// </summary>
        /// <param name="key">The 32 byte key.</param>
        /// <param name="plaintext">The blob to seal.</param>
        /// <param name="aad">The associated data, authenticated but not encrypted.</param>
        /// <returns>The sealed blob: nonce, ciphertext and tag.</returns>
        /// <exception cref="ArgumentException">The key is not 32 bytes long.</exception>
        /// <exception cref="ArgumentOutOfRangeException">The blob is larger than <see cref="MaximumBlobLength"/>.</exception>
        public static byte[] Seal(ReadOnlySpan<byte> key, ReadOnlySpan<byte> plaintext, ReadOnlySpan<byte> aad)
        {
            if (plaintext.Length > MaximumBlobLength)
            {
                throw new ArgumentOutOfRangeException(nameof(plaintext), "A blob can be at most " + MaximumBlobLength.ToString(System.Globalization.CultureInfo.InvariantCulture) + " bytes long.");
            }

            Span<byte> nonce = stackalloc byte[NonceLength];
            RandomNumberGenerator.Fill(nonce);
            return SealWithNonce(key, nonce, plaintext, aad);
        }

        /// <summary>
        /// Opens a sealed blob.
        /// </summary>
        /// <param name="key">The 32 byte key.</param>
        /// <param name="sealedBlob">The sealed blob: nonce, ciphertext and tag.</param>
        /// <param name="aad">The associated data.</param>
        /// <param name="plaintext">The plaintext, or an empty array when the blob cannot be opened.</param>
        /// <returns>False when the input is too short or the tag does not authenticate.</returns>
        public static bool TryOpen(ReadOnlySpan<byte> key, ReadOnlySpan<byte> sealedBlob, ReadOnlySpan<byte> aad, out byte[] plaintext)
        {
            plaintext = Array.Empty<byte>();
            if (key.Length != AesGcm256.KeyLength || sealedBlob.Length < SealedOverhead)
            {
                return false;
            }

            int plaintextLength = sealedBlob.Length - SealedOverhead;
            byte[] buffer = SecretBuffer.Allocate(plaintextLength);
            bool opened = false;
            try
            {
                ReadOnlySpan<byte> nonce = sealedBlob.Slice(0, NonceLength);
                if (!AesGcm256.TryOpen(key, nonce, sealedBlob.Slice(NonceLength), aad, buffer.AsSpan(0, plaintextLength)))
                {
                    return false;
                }

                plaintext = buffer;
                opened = true;
                return true;
            }
            finally
            {
                if (!opened)
                {
                    CryptographicOperations.ZeroMemory(buffer);
                }
            }
        }

        /// <summary>
        /// Seals a blob with a caller chosen nonce. Internal so tests and the vector generator can reproduce bytes.
        /// </summary>
        /// <param name="key">The 32 byte key.</param>
        /// <param name="nonce">The 12 byte nonce.</param>
        /// <param name="plaintext">The blob to seal.</param>
        /// <param name="aad">The associated data.</param>
        /// <returns>The sealed blob.</returns>
        internal static byte[] SealWithNonce(ReadOnlySpan<byte> key, ReadOnlySpan<byte> nonce, ReadOnlySpan<byte> plaintext, ReadOnlySpan<byte> aad)
        {
            if (plaintext.Length > MaximumBlobLength)
            {
                throw new ArgumentOutOfRangeException(nameof(plaintext), "A blob can be at most " + MaximumBlobLength.ToString(System.Globalization.CultureInfo.InvariantCulture) + " bytes long.");
            }

            byte[] sealedBlob = GC.AllocateUninitializedArray<byte>(SealedOverhead + plaintext.Length, pinned: true);
            bool sealedOk = false;
            try
            {
                nonce.CopyTo(sealedBlob);
                AesGcm256.Seal(key, nonce, plaintext, aad, sealedBlob.AsSpan(NonceLength));
                sealedOk = true;
                return sealedBlob;
            }
            finally
            {
                // Zero the partial blob when sealing failed; the exception propagates to the caller.
                if (!sealedOk)
                {
                    CryptographicOperations.ZeroMemory(sealedBlob);
                }
            }
        }
    }
}
