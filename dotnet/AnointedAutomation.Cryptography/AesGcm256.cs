// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Security.Cryptography;
using AnointedAutomation.Optimization.Logging;

namespace AnointedAutomation.Cryptography
{
    /// <summary>
    /// AES-256-GCM from NIST SP 800-38D with a 12 byte nonce and a 16 byte tag, wrapping the base class library
    /// implementation. The sealed form is the ciphertext followed by the tag.
    /// </summary>
    public static class AesGcm256
    {
        /// <summary>
        /// The length, in bytes, of an AES-256 key.
        /// </summary>
        public const int KeyLength = 32;

        /// <summary>
        /// The length, in bytes, of a GCM nonce.
        /// </summary>
        public const int NonceLength = 12;

        /// <summary>
        /// The length, in bytes, of a GCM tag.
        /// </summary>
        public const int TagLength = 16;

        /// <summary>
        /// Seals plaintext into ciphertext followed by the authentication tag.
        /// </summary>
        /// <param name="key">The 32 byte key.</param>
        /// <param name="nonce">The 12 byte nonce.</param>
        /// <param name="plaintext">The plaintext.</param>
        /// <param name="aad">The associated data, or an empty span.</param>
        /// <param name="ciphertextAndTag">The destination, exactly the plaintext length plus 16 bytes.</param>
        /// <exception cref="ArgumentException">A span has the wrong length.</exception>
        public static void Seal(ReadOnlySpan<byte> key, ReadOnlySpan<byte> nonce, ReadOnlySpan<byte> plaintext, ReadOnlySpan<byte> aad, Span<byte> ciphertextAndTag)
        {
            ValidateKeyAndNonce(key, nonce);
            if (ciphertextAndTag.Length != plaintext.Length + TagLength)
            {
                throw new ArgumentException("The destination must be the plaintext length plus " + TagLength.ToString(System.Globalization.CultureInfo.InvariantCulture) + " bytes.", nameof(ciphertextAndTag));
            }
            using AesGcm gcm = new AesGcm(key, TagLength);
            Span<byte> tag = ciphertextAndTag.Slice(plaintext.Length, TagLength);
            gcm.Encrypt(nonce, plaintext, ciphertextAndTag.Slice(0, plaintext.Length), tag, aad);
        }

        /// <summary>
        /// Opens ciphertext followed by the authentication tag.
        /// </summary>
        /// <param name="key">The 32 byte key.</param>
        /// <param name="nonce">The 12 byte nonce.</param>
        /// <param name="ciphertextAndTag">The ciphertext followed by the 16 byte tag.</param>
        /// <param name="aad">The associated data, or an empty span.</param>
        /// <param name="plaintext">The destination, exactly the ciphertext length.</param>
        /// <returns>True when the tag authenticates; false otherwise, with the destination zeroed.</returns>
        /// <exception cref="ArgumentException">A span has the wrong length.</exception>
        public static bool TryOpen(ReadOnlySpan<byte> key, ReadOnlySpan<byte> nonce, ReadOnlySpan<byte> ciphertextAndTag, ReadOnlySpan<byte> aad, Span<byte> plaintext)
        {
            if (ciphertextAndTag.Length < TagLength)
            {
                throw new ArgumentException("The sealed value must hold at least the " + TagLength.ToString(System.Globalization.CultureInfo.InvariantCulture) + " byte tag.", nameof(ciphertextAndTag));
            }

            int ciphertextLength = ciphertextAndTag.Length - TagLength;
            ValidateKeyAndNonce(key, nonce);
            if (plaintext.Length != ciphertextLength)
            {
                throw new ArgumentException("The destination must be the ciphertext length.", nameof(plaintext));
            }
            using AesGcm gcm = new AesGcm(key, TagLength);
            try
            {
                gcm.Decrypt(nonce, ciphertextAndTag.Slice(0, ciphertextLength), ciphertextAndTag.Slice(ciphertextLength, TagLength), plaintext, aad);
                return true;
            }
            catch (CryptographicException ex)
            {
                // Key, nonce, associated data and plaintext are never logged: the exception text names none of them.
                LogMessage.Warning("AES-256-GCM open failed: the sealed value did not authenticate (wrong key, nonce or associated data, or a changed value).", ex);
                CryptographicOperations.ZeroMemory(plaintext);
                return false;
            }
        }

        private static void ValidateKeyAndNonce(ReadOnlySpan<byte> key, ReadOnlySpan<byte> nonce)
        {
            if (key.Length != KeyLength)
            {
                throw new ArgumentException("An AES-256 key must be " + KeyLength.ToString(System.Globalization.CultureInfo.InvariantCulture) + " bytes long.", nameof(key));
            }

            if (nonce.Length != NonceLength)
            {
                throw new ArgumentException("A GCM nonce must be " + NonceLength.ToString(System.Globalization.CultureInfo.InvariantCulture) + " bytes long.", nameof(nonce));
            }
        }
    }
}
