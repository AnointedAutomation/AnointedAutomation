// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Buffers.Binary;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using AnointedAutomation.Optimization.Logging;

namespace AnointedAutomation.Cryptography
{
    /// <summary>
    /// A streaming encrypted backup container using the STREAM construction with AES-256-GCM. Each segment is sealed
    /// with the nonce prefix, a 32 bit segment counter and a final-segment byte, and every segment authenticates the
    /// 33 byte header as associated data, so a reordered, dropped or truncated segment is detected. A plaintext
    /// segment is written to the destination only after it authenticated.
    /// </summary>
    public static class BackupContainer
    {
        /// <summary>
        /// The default plaintext segment size in bytes.
        /// </summary>
        public const uint DefaultSegmentSize = 65536;

        /// <summary>
        /// The only format byte this library writes.
        /// </summary>
        public const byte Format = 0x01;

        /// <summary>
        /// The header length in bytes: magic, format, flags, salt, nonce prefix and segment size.
        /// </summary>
        public const int HeaderLength = 33;

        /// <summary>
        /// The flag bit that says the key was given directly instead of derived from a password.
        /// </summary>
        public const byte KeyGivenFlag = 0x01;

        private const int KeyLength = AesGcm256.KeyLength;

        /// <summary>
        /// The four magic bytes at the start of a backup.
        /// </summary>
        public const string Magic = "AABK";

        /// <summary>
        /// The largest segment size a reader accepts.
        /// </summary>
        public const uint MaximumSegmentSize = 1048576;

        /// <summary>
        /// The smallest segment size a reader accepts.
        /// </summary>
        public const uint MinimumSegmentSize = 4096;

        private const int NonceLength = AesGcm256.NonceLength;

        /// <summary>
        /// The nonce prefix length in bytes.
        /// </summary>
        public const int NoncePrefixLength = 7;

        /// <summary>
        /// The salt length in bytes; it is zero when the key was given directly.
        /// </summary>
        public const int SaltLength = 16;
        /// <summary>
        /// The GCM tag length in bytes.
        /// </summary>
        public const int TagLength = AesGcm256.TagLength;
        private static readonly byte[] MagicBytes = Encoding.ASCII.GetBytes(Magic);

        /// <summary>
        /// Says whether the first four bytes are the backup magic.
        /// </summary>
        /// <param name="first4">The first bytes of a file, which may be shorter than four.</param>
        /// <returns>True when the bytes start with the backup magic.</returns>
        public static bool LooksLikeBackup(ReadOnlySpan<byte> first4)
        {
            return first4.Length >= MagicBytes.Length && first4.Slice(0, MagicBytes.Length).SequenceEqual(MagicBytes);
        }

        /// <summary>
        /// Seals a plaintext stream into a backup stream with a key derived from the password by PBKDF2-HMAC-SHA-512.
        /// </summary>
        /// <param name="plaintext">The stream to read.</param>
        /// <param name="destination">The stream to write the backup to; it is left open.</param>
        /// <param name="password">The password.</param>
        /// <remarks>
        /// A caller handling a real password should use the <see cref="Seal(Stream, Stream, ReadOnlySpan{byte})"/>
        /// overload with a pinned buffer it zeroes itself, because a string cannot be zeroed.
        /// </remarks>
        /// <exception cref="ArgumentNullException">A stream or the password is null.</exception>
        /// <exception cref="ArgumentException">The password is empty.</exception>
        public static void Seal(Stream plaintext, Stream destination, string password)
        {
            if (plaintext == null)
            {
                throw new ArgumentNullException(nameof(plaintext));
            }

            if (destination == null)
            {
                throw new ArgumentNullException(nameof(destination));
            }

            if (password == null)
            {
                throw new ArgumentNullException(nameof(password));
            }

            if (password.Length == 0)
            {
                throw new ArgumentException("A backup password cannot be empty.", nameof(password));
            }

            byte[] encoded = Pbkdf2.EncodeUtf8Password(password);
            try
            {
                Seal(plaintext, destination, encoded);
            }
            finally
            {
                CryptographicOperations.ZeroMemory(encoded);
            }
        }

        /// <summary>
        /// Seals a plaintext stream into a backup stream with a key derived from a password the caller holds as bytes,
        /// so the library never allocates a copy of it.
        /// </summary>
        /// <param name="plaintext">The stream to read.</param>
        /// <param name="destination">The stream to write the backup to; it is left open.</param>
        /// <param name="password">The password bytes, normally its UTF-8 encoding, at least one byte long.</param>
        /// <exception cref="ArgumentNullException">A stream is null.</exception>
        /// <exception cref="ArgumentException">The password is empty.</exception>
        public static void Seal(Stream plaintext, Stream destination, ReadOnlySpan<byte> password)
        {
            if (plaintext == null)
            {
                throw new ArgumentNullException(nameof(plaintext));
            }

            if (destination == null)
            {
                throw new ArgumentNullException(nameof(destination));
            }

            if (password.IsEmpty)
            {
                throw new ArgumentException("A backup password cannot be empty.", nameof(password));
            }

            byte[] salt = new byte[SaltLength];
            byte[] noncePrefix = new byte[NoncePrefixLength];
            RandomNumberGenerator.Fill(salt);
            RandomNumberGenerator.Fill(noncePrefix);
            byte[] key = SecretBuffer.Allocate(KeyLength);
            try
            {
                Pbkdf2.DeriveSha512(password, salt, Pbkdf2.RecoveryIterations, key);
                SealCore(plaintext, destination, key, 0, salt, noncePrefix, DefaultSegmentSize);
            }
            finally
            {
                CryptographicOperations.ZeroMemory(key);
                CryptographicOperations.ZeroMemory(salt);
                CryptographicOperations.ZeroMemory(noncePrefix);
            }
        }

        /// <summary>
        /// Seals a plaintext stream into a backup stream with a 32 byte key given directly.
        /// </summary>
        /// <param name="plaintext">The stream to read.</param>
        /// <param name="destination">The stream to write the backup to; it is left open.</param>
        /// <param name="key32">The 32 byte key.</param>
        /// <exception cref="ArgumentNullException">A stream is null.</exception>
        /// <exception cref="ArgumentException">The key is not 32 bytes.</exception>
        public static void SealWithKey(Stream plaintext, Stream destination, ReadOnlySpan<byte> key32)
        {
            if (plaintext == null)
            {
                throw new ArgumentNullException(nameof(plaintext));
            }

            if (destination == null)
            {
                throw new ArgumentNullException(nameof(destination));
            }

            if (key32.Length != KeyLength)
            {
                throw new ArgumentException("A backup key must be 32 bytes.", nameof(key32));
            }

            byte[] noncePrefix = new byte[NoncePrefixLength];
            RandomNumberGenerator.Fill(noncePrefix);
            byte[] key = SecretBuffer.Allocate(KeyLength);
            try
            {
                key32.CopyTo(key);
                SealCore(plaintext, destination, key, KeyGivenFlag, new byte[SaltLength], noncePrefix, DefaultSegmentSize);
            }
            finally
            {
                CryptographicOperations.ZeroMemory(key);
                CryptographicOperations.ZeroMemory(noncePrefix);
            }
        }

        /// <summary>
        /// Opens a password protected backup into the destination stream.
        /// </summary>
        /// <param name="source">The backup stream to read; it is left open.</param>
        /// <param name="destination">The stream to write the plaintext to; it is left open.</param>
        /// <param name="password">The password.</param>
        /// <returns><see cref="BackupOpenError.None"/> on success; otherwise why the backup was refused.</returns>
        /// <remarks>
        /// A caller handling a real password should use the
        /// <see cref="TryOpen(Stream, Stream, ReadOnlySpan{byte})"/> overload with a pinned buffer it zeroes itself,
        /// because a string cannot be zeroed.
        /// </remarks>
        public static BackupOpenError TryOpen(Stream source, Stream destination, string password)
        {
            if (source == null || destination == null || password == null || password.Length == 0)
            {
                return BackupOpenError.Malformed;
            }

            byte[] encoded = Pbkdf2.EncodeUtf8Password(password);
            try
            {
                return TryOpen(source, destination, encoded);
            }
            finally
            {
                CryptographicOperations.ZeroMemory(encoded);
            }
        }

        /// <summary>
        /// Opens a password protected backup into the destination stream with a password the caller holds as bytes, so
        /// the library never allocates a copy of it.
        /// </summary>
        /// <param name="source">The backup stream to read; it is left open.</param>
        /// <param name="destination">The stream to write the plaintext to; it is left open.</param>
        /// <param name="password">The password bytes, normally its UTF-8 encoding.</param>
        /// <returns><see cref="BackupOpenError.None"/> on success; otherwise why the backup was refused.</returns>
        public static BackupOpenError TryOpen(Stream source, Stream destination, ReadOnlySpan<byte> password)
        {
            if (source == null || destination == null || password.IsEmpty)
            {
                return BackupOpenError.Malformed;
            }

            return OpenCore(source, destination, true, password, ReadOnlySpan<byte>.Empty, 0);
        }

        /// <summary>
        /// Opens a backup sealed with a directly given key into the destination stream.
        /// </summary>
        /// <param name="source">The backup stream to read; it is left open.</param>
        /// <param name="destination">The stream to write the plaintext to; it is left open.</param>
        /// <param name="key32">The 32 byte key.</param>
        /// <returns><see cref="BackupOpenError.None"/> on success; otherwise why the backup was refused.</returns>
        public static BackupOpenError TryOpenWithKey(Stream source, Stream destination, ReadOnlySpan<byte> key32)
        {
            if (source == null || destination == null || key32.Length != KeyLength)
            {
                return BackupOpenError.Malformed;
            }

            return OpenCore(source, destination, false, ReadOnlySpan<byte>.Empty, key32, KeyGivenFlag);
        }

        /// <summary>
        /// Seals with caller chosen salt and nonce prefix, so a vector can reproduce the bytes.
        /// </summary>
        internal static byte[] SealWithRandomness(string password, ReadOnlySpan<byte> plaintext, ReadOnlySpan<byte> salt, ReadOnlySpan<byte> noncePrefix, uint segmentSize)
        {
            if (salt.Length != SaltLength || noncePrefix.Length != NoncePrefixLength)
            {
                throw new ArgumentException("A backup needs a 16 byte salt and a 7 byte nonce prefix.");
            }

            using (MemoryStream destination = new MemoryStream())
            {
                byte[] key = SecretBuffer.Allocate(KeyLength);
                try
                {
                    Pbkdf2.DeriveSha512(password, salt, Pbkdf2.RecoveryIterations, key);
                    using (MemoryStream source = new MemoryStream(plaintext.ToArray(), false))
                    {
                        SealCore(source, destination, key, 0, salt, noncePrefix, segmentSize);
                    }

                    return destination.ToArray();
                }
                finally
                {
                    CryptographicOperations.ZeroMemory(key);
                }
            }
        }

        private static byte[] BuildHeader(byte flags, ReadOnlySpan<byte> salt, ReadOnlySpan<byte> noncePrefix, uint segmentSize)
        {
            byte[] header = new byte[HeaderLength];
            MagicBytes.CopyTo(header, 0);
            header[4] = Format;
            header[5] = flags;
            salt.CopyTo(header.AsSpan(6));
            noncePrefix.CopyTo(header.AsSpan(6 + SaltLength));
            BinaryPrimitives.WriteUInt32BigEndian(header.AsSpan(6 + SaltLength + NoncePrefixLength, 4), segmentSize);
            return header;
        }

        private static void BuildNonce(ReadOnlySpan<byte> noncePrefix, uint index, bool last, Span<byte> nonce)
        {
            noncePrefix.CopyTo(nonce);
            BinaryPrimitives.WriteUInt32BigEndian(nonce.Slice(NoncePrefixLength, 4), index);
            nonce[NoncePrefixLength + 4] = last ? (byte)1 : (byte)0;
        }

        private static BackupOpenError OpenCore(Stream source, Stream destination, bool hasPassword, ReadOnlySpan<byte> password, ReadOnlySpan<byte> directKey, byte expectedFlags)
        {
            byte[] header = new byte[HeaderLength];
            BackupOpenError headerError = ReadHeader(source, header, expectedFlags, out uint segmentSize);
            if (headerError != BackupOpenError.None)
            {
                return headerError;
            }

            byte[] key = SecretBuffer.Allocate(KeyLength);
            byte[] cipherBuffer = SecretBuffer.Allocate((int)segmentSize + TagLength);
            byte[] plainBuffer = SecretBuffer.Allocate((int)segmentSize);
            try
            {
                if (hasPassword)
                {
                    Pbkdf2.DeriveSha512(password, header.AsSpan(6, SaltLength), Pbkdf2.RecoveryIterations, key);
                }
                else
                {
                    directKey.CopyTo(key);
                }

                return OpenSegments(source, destination, header, key, cipherBuffer, plainBuffer);
            }
            catch (ArgumentException ex)
            {
                LogMessage.Warning("Opening a backup container failed: the container is malformed.", ex);
                return BackupOpenError.Malformed;
            }
            catch (CryptographicException ex)
            {
                LogMessage.Warning("Opening a backup container failed: a cryptographic operation rejected the container.", ex);
                return BackupOpenError.AuthFailed;
            }
            finally
            {
                CryptographicOperations.ZeroMemory(key);
                CryptographicOperations.ZeroMemory(cipherBuffer);
                CryptographicOperations.ZeroMemory(plainBuffer);
            }
        }

        private static (bool Authenticated, bool Last) OpenSegment(byte[] key, ReadOnlySpan<byte> noncePrefix, uint index, byte[] cipherBuffer, int filled, byte[] header, byte[] plainBuffer)
        {
            bool last;
            bool authenticated;
            if (filled < cipherBuffer.Length)
            {
                last = true;
                authenticated = TryOpenSegment(key, noncePrefix, index, true, cipherBuffer.AsSpan(0, filled), header, plainBuffer);
            }
            else
            {
                authenticated = TryOpenSegment(key, noncePrefix, index, false, cipherBuffer.AsSpan(0, filled), header, plainBuffer);
                last = false;
                if (!authenticated)
                {
                    authenticated = TryOpenSegment(key, noncePrefix, index, true, cipherBuffer.AsSpan(0, filled), header, plainBuffer);
                    last = authenticated;
                }
            }
            return (authenticated, last);
        }


        private static BackupOpenError OpenSegments(Stream source, Stream destination, byte[] header, byte[] key, byte[] cipherBuffer, byte[] plainBuffer)
        {
            ReadOnlySpan<byte> noncePrefix = header.AsSpan(6 + SaltLength, NoncePrefixLength);
            uint index = 0;
            while (true)
            {
                int filled = ReadBlock(source, cipherBuffer, 0, cipherBuffer.Length);
                if (filled == 0)
                {
                    return BackupOpenError.Truncated;
                }

                if (filled < TagLength)
                {
                    return BackupOpenError.Malformed;
                }

                (bool authenticated, bool last) = OpenSegment(key, noncePrefix, index, cipherBuffer, filled, header, plainBuffer);

                if (!authenticated)
                {
                    return BackupOpenError.AuthFailed;
                }

                destination.Write(plainBuffer, 0, filled - TagLength);
                CryptographicOperations.ZeroMemory(plainBuffer);
                CryptographicOperations.ZeroMemory(cipherBuffer);
                if (last)
                {
                    return source.ReadByte() >= 0 ? BackupOpenError.TrailingData : BackupOpenError.None;
                }

                if (index == uint.MaxValue)
                {
                    return BackupOpenError.Malformed;
                }

                index++;
            }
        }

        private static int ReadBlock(Stream stream, byte[] buffer, int offset, int count)
        {
            int read = 0;
            while (read < count)
            {
                int chunk = stream.Read(buffer, offset + read, count - read);
                if (chunk == 0)
                {
                    break;
                }

                read += chunk;
            }

            return read;
        }

        private static BackupOpenError ReadHeader(Stream source, byte[] header, byte expectedFlags, out uint segmentSize)
        {
            segmentSize = 0;
            if (ReadBlock(source, header, 0, header.Length) != header.Length)
            {
                return BackupOpenError.Malformed;
            }

            if (!header.AsSpan(0, MagicBytes.Length).SequenceEqual(MagicBytes))
            {
                return BackupOpenError.Malformed;
            }

            if (header[4] != Format)
            {
                return BackupOpenError.UnsupportedFormat;
            }

            byte flags = header[5];
            if ((flags & 0xFE) != 0)
            {
                return BackupOpenError.Malformed;
            }

            if (flags != expectedFlags)
            {
                return BackupOpenError.UnsupportedFormat;
            }

            segmentSize = BinaryPrimitives.ReadUInt32BigEndian(header.AsSpan(29, 4));
            if (segmentSize < MinimumSegmentSize || segmentSize > MaximumSegmentSize)
            {
                return BackupOpenError.Malformed;
            }
            return BackupOpenError.None;
        }

        private static void SealCore(Stream plaintext, Stream destination, byte[] key, byte flags, ReadOnlySpan<byte> salt, ReadOnlySpan<byte> noncePrefix, uint segmentSize)
        {
            if (segmentSize < MinimumSegmentSize || segmentSize > MaximumSegmentSize)
            {
                throw new ArgumentOutOfRangeException(nameof(segmentSize), "A backup segment size is 4096 to 1048576 bytes.");
            }

            byte[] header = BuildHeader(flags, salt, noncePrefix, segmentSize);
            destination.Write(header, 0, header.Length);
            byte[] current = SecretBuffer.Allocate((int)segmentSize);
            byte[] next = SecretBuffer.Allocate((int)segmentSize);
            byte[] sealedSegment = SecretBuffer.Allocate((int)segmentSize + TagLength);
            Span<byte> nonce = stackalloc byte[NonceLength];
            try
            {
                int currentLength = ReadBlock(plaintext, current, 0, current.Length);
                uint index = 0;
                while (true)
                {
                    int nextLength = ReadBlock(plaintext, next, 0, next.Length);
                    bool last = nextLength == 0;
                    if (index == uint.MaxValue && !last)
                    {
                        throw new InvalidOperationException("The backup reached its maximum segment count.");
                    }

                    BuildNonce(noncePrefix, index, last, nonce);
                    int sealedLength = currentLength + TagLength;
                    AesGcm256.Seal(key, nonce, current.AsSpan(0, currentLength), header, sealedSegment.AsSpan(0, sealedLength));
                    destination.Write(sealedSegment, 0, sealedLength);
                    if (last)
                    {
                        break;
                    }

                    byte[] swap = current;
                    current = next;
                    next = swap;
                    currentLength = nextLength;
                    index++;
                }
            }
            finally
            {
                CryptographicOperations.ZeroMemory(current);
                CryptographicOperations.ZeroMemory(next);
                CryptographicOperations.ZeroMemory(sealedSegment);
                CryptographicOperations.ZeroMemory(header);
            }
        }

        private static bool TryOpenSegment(byte[] key, ReadOnlySpan<byte> noncePrefix, uint index, bool last, ReadOnlySpan<byte> ciphertext, byte[] header, byte[] plainBuffer)
        {
            Span<byte> nonce = stackalloc byte[NonceLength];
            BuildNonce(noncePrefix, index, last, nonce);
            return AesGcm256.TryOpen(key, nonce, ciphertext, header, plainBuffer.AsSpan(0, ciphertext.Length - TagLength));
        }
    }
}
