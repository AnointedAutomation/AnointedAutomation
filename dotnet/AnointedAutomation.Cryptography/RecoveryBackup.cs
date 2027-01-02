// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Security.Cryptography;
using AnointedAutomation.Logging;

using static AnointedAutomation.Cryptography.AesGcm256;

namespace AnointedAutomation.Cryptography
{

    /// <summary>
    /// Seals and opens a password protected recovery backup: a format byte, a random salt, a random nonce, the
    /// ciphertext and the tag, with the key derived by PBKDF2-HMAC-SHA-512.
    /// </summary>
    public static class RecoveryBackup
    {
        /// <summary>
        /// The only format byte this library writes.
        /// </summary>
        public const byte Format = WireFormats.Blob;

        private const int HeaderLength = 1 + SaltLength + NonceLength;
        /// <summary>
        /// The largest backup that can be sealed.
        /// </summary>
        public const int MaximumBackupLength = int.MaxValue - 64;
        /// <summary>
        /// The salt length in bytes.
        /// </summary>
        public const int SaltLength = BackupContainer.SaltLength;

        /// <summary>
        /// Seals a recovery backup: format byte, random salt, random nonce, ciphertext and tag.
        /// </summary>
        /// <param name="password">The password.</param>
        /// <param name="plaintext">The backup contents.</param>
        /// <returns>The sealed backup.</returns>
        /// <remarks>
        /// A caller handling a real password should use the <see cref="Seal(ReadOnlySpan{byte}, ReadOnlySpan{byte})"/>
        /// overload with a pinned buffer it zeroes itself, because a string cannot be zeroed.
        /// </remarks>
        /// <exception cref="ArgumentNullException">The password is null.</exception>
        /// <exception cref="ArgumentException">The password is empty.</exception>
        /// <exception cref="ArgumentOutOfRangeException">The contents are too large.</exception>
        public static byte[] Seal(string password, ReadOnlySpan<byte> plaintext)
        {
            if (password == null)
            {
                throw new ArgumentNullException(nameof(password));
            }

            if (password.Length == 0)
            {
                throw new ArgumentException("A recovery password cannot be empty.", nameof(password));
            }

            byte[] encoded = Pbkdf2.EncodeUtf8Password(password);
            try
            {
                return Seal(encoded, plaintext);
            }
            finally
            {
                CryptographicOperations.ZeroMemory(encoded);
            }
        }

        /// <summary>
        /// Seals a recovery backup from a password the caller holds as bytes, so the library never allocates a copy of
        /// it.
        /// </summary>
        /// <param name="password">The password bytes, normally its UTF-8 encoding, at least one byte long.</param>
        /// <param name="plaintext">The backup contents.</param>
        /// <returns>The sealed backup.</returns>
        /// <exception cref="ArgumentException">The password is empty.</exception>
        /// <exception cref="ArgumentOutOfRangeException">The contents are too large.</exception>
        public static byte[] Seal(ReadOnlySpan<byte> password, ReadOnlySpan<byte> plaintext)
        {
            if (password.IsEmpty)
            {
                throw new ArgumentException("A recovery password cannot be empty.", nameof(password));
            }

            if (plaintext.Length > MaximumBackupLength)
            {
                throw new ArgumentOutOfRangeException(nameof(plaintext), "A recovery backup can be at most " + MaximumBackupLength.ToString(System.Globalization.CultureInfo.InvariantCulture) + " bytes long.");
            }

            Span<byte> salt = stackalloc byte[SaltLength];
            Span<byte> nonce = stackalloc byte[NonceLength];
            RandomNumberGenerator.Fill(salt);
            RandomNumberGenerator.Fill(nonce);
            return SealWithSalt(password, salt, nonce, plaintext);
        }

        /// <summary>
        /// Opens a recovery backup. A wrong password, a changed byte, a truncated input and an unknown format byte all
        /// return false; the method never throws on a malformed input.
        /// </summary>
        /// <param name="password">The password.</param>
        /// <param name="sealedBackup">The sealed backup.</param>
        /// <param name="plaintext">The contents, or an empty array when the backup cannot be opened.</param>
        /// <returns>True only when the backup authenticated.</returns>
        /// <remarks>
        /// A caller handling a real password should use the
        /// <see cref="TryOpen(ReadOnlySpan{byte}, ReadOnlySpan{byte}, out byte[])"/> overload with a pinned buffer it
        /// zeroes itself, because a string cannot be zeroed.
        /// </remarks>
        public static bool TryOpen(string password, ReadOnlySpan<byte> sealedBackup, out byte[] plaintext)
        {
            plaintext = Array.Empty<byte>();
            if (password == null || password.Length == 0 || sealedBackup.Length < HeaderLength + TagLength)
            {
                return false;
            }

            byte[] encoded = Pbkdf2.EncodeUtf8Password(password);
            try
            {
                return TryOpen(encoded, sealedBackup, out plaintext);
            }
            finally
            {
                CryptographicOperations.ZeroMemory(encoded);
            }
        }

        /// <summary>
        /// Opens a recovery backup with a password the caller holds as bytes. A wrong password, a changed byte, a
        /// truncated input and an unknown format byte all return false; the method never throws on a malformed input.
        /// </summary>
        /// <param name="password">The password bytes, normally its UTF-8 encoding.</param>
        /// <param name="sealedBackup">The sealed backup.</param>
        /// <param name="plaintext">The contents, or an empty array when the backup cannot be opened.</param>
        /// <returns>True only when the backup authenticated.</returns>
        public static bool TryOpen(ReadOnlySpan<byte> password, ReadOnlySpan<byte> sealedBackup, out byte[] plaintext)
        {
            plaintext = Array.Empty<byte>();
            if (password.IsEmpty || sealedBackup.Length < HeaderLength + TagLength)
            {
                return false;
            }

            if (sealedBackup[0] != Format)
            {
                return false;
            }

            int plaintextLength = sealedBackup.Length - HeaderLength - TagLength;
            ReadOnlySpan<byte> salt = sealedBackup.Slice(1, SaltLength);
            ReadOnlySpan<byte> nonce = sealedBackup.Slice(1 + SaltLength, NonceLength);
            ReadOnlySpan<byte> aad = sealedBackup.Slice(0, 1 + SaltLength);
            byte[] key = SecretBuffer.Allocate(KeyLength);
            byte[] buffer = SecretBuffer.Allocate(plaintextLength);
            bool opened = false;
            try
            {
                Pbkdf2.DeriveSha512(password, salt, Pbkdf2.RecoveryIterations, key);
                if (!AesGcm256.TryOpen(key, nonce, sealedBackup.Slice(HeaderLength), aad, buffer.AsSpan(0, plaintextLength)))
                {
                    return false;
                }

                plaintext = buffer;
                opened = true;
                return true;
            }
            catch (ArgumentException ex)
            {
                LogMessage.Warning("Opening a recovery backup failed: an argument was rejected while deriving the key or opening the backup.", ex);
                return false;
            }
            finally
            {
                CryptographicOperations.ZeroMemory(key);
                if (!opened)
                {
                    CryptographicOperations.ZeroMemory(buffer);
                }
            }
        }

        /// <summary>
        /// Seals a backup with a caller chosen salt and nonce. Internal so tests and the vector generator can reproduce
        /// bytes.
        /// </summary>
        /// <param name="password">The password.</param>
        /// <param name="salt">The 16 byte salt.</param>
        /// <param name="nonce">The 12 byte nonce.</param>
        /// <param name="plaintext">The backup contents.</param>
        /// <returns>The sealed backup.</returns>
        internal static byte[] SealWithSalt(string password, ReadOnlySpan<byte> salt, ReadOnlySpan<byte> nonce, ReadOnlySpan<byte> plaintext)
        {
            byte[] encoded = Pbkdf2.EncodeUtf8Password(password);
            try
            {
                return SealWithSalt(encoded, salt, nonce, plaintext);
            }
            finally
            {
                CryptographicOperations.ZeroMemory(encoded);
            }
        }

        /// <summary>
        /// Seals a backup from password bytes with a caller chosen salt and nonce.
        /// </summary>
        /// <param name="password">The password bytes.</param>
        /// <param name="salt">The 16 byte salt.</param>
        /// <param name="nonce">The 12 byte nonce.</param>
        /// <param name="plaintext">The backup contents.</param>
        /// <returns>The sealed backup.</returns>
        internal static byte[] SealWithSalt(ReadOnlySpan<byte> password, ReadOnlySpan<byte> salt, ReadOnlySpan<byte> nonce, ReadOnlySpan<byte> plaintext)
        {
            if (salt.Length != SaltLength || nonce.Length != NonceLength)
            {
                throw new ArgumentException("A recovery backup needs a " + SaltLength.ToString(System.Globalization.CultureInfo.InvariantCulture) + " byte salt and a " + NonceLength.ToString(System.Globalization.CultureInfo.InvariantCulture) + " byte nonce.");
            }

            if (plaintext.Length > MaximumBackupLength)
            {
                throw new ArgumentOutOfRangeException(nameof(plaintext), "A recovery backup can be at most " + MaximumBackupLength.ToString(System.Globalization.CultureInfo.InvariantCulture) + " bytes long.");
            }

            byte[] key = SecretBuffer.Allocate(KeyLength);
            byte[] sealedBackup = GC.AllocateUninitializedArray<byte>(HeaderLength + plaintext.Length + TagLength, pinned: true);
            bool sealedOk = false;
            try
            {
                Pbkdf2.DeriveSha512(password, salt, Pbkdf2.RecoveryIterations, key);
                sealedBackup[0] = Format;
                salt.CopyTo(sealedBackup.AsSpan(1));
                nonce.CopyTo(sealedBackup.AsSpan(1 + SaltLength));
                ReadOnlySpan<byte> aad = sealedBackup.AsSpan(0, 1 + SaltLength);
                AesGcm256.Seal(key, nonce, plaintext, aad, sealedBackup.AsSpan(HeaderLength));
                sealedOk = true;
                return sealedBackup;
            }
            finally
            {
                CryptographicOperations.ZeroMemory(key);
                if (!sealedOk)
                {
                    CryptographicOperations.ZeroMemory(sealedBackup);
                }
            }
        }
    }
}
