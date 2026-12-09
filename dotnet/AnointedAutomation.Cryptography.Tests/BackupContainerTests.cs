// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Buffers.Binary;
using System.IO;
using System.Text.Json;
using AnointedAutomation.Cryptography;
using Xunit;

namespace AnointedAutomation.Cryptography.Tests
{
    /// <summary>Proves the STREAM backup container round trips every size and refuses truncation, tampering and reordering.</summary>
    public class BackupContainerTests
    {
        private static readonly byte[] Key = Fill(0x51, 32);
        private const string Password = "backup-test-password";

        private static byte[] Fill(byte value, int length)
        {
            byte[] bytes = new byte[length];
            for (int index = 0; index < length; index++)
            {
                bytes[index] = value;
            }

            return bytes;
        }

        private static byte[] Sequence(int length)
        {
            byte[] bytes = new byte[length];
            for (int index = 0; index < length; index++)
            {
                bytes[index] = (byte)(index * 31);
            }

            return bytes;
        }

        private static byte[] SealWithPassword(byte[] plaintext)
        {
            using MemoryStream source = new MemoryStream(plaintext, false);
            using MemoryStream destination = new MemoryStream();
            BackupContainer.Seal(source, destination, Password);
            return destination.ToArray();
        }

        private static byte[] SealWithKey(byte[] plaintext)
        {
            using MemoryStream source = new MemoryStream(plaintext, false);
            using MemoryStream destination = new MemoryStream();
            BackupContainer.SealWithKey(source, destination, Key);
            return destination.ToArray();
        }

        private static BackupOpenError OpenWithPassword(byte[] sealedBackup, out byte[] plaintext)
        {
            using MemoryStream source = new MemoryStream(sealedBackup, false);
            using MemoryStream destination = new MemoryStream();
            BackupOpenError error = BackupContainer.TryOpen(source, destination, Password);
            plaintext = destination.ToArray();
            return error;
        }

        private static BackupOpenError OpenWithKey(byte[] sealedBackup, out byte[] plaintext)
        {
            using MemoryStream source = new MemoryStream(sealedBackup, false);
            using MemoryStream destination = new MemoryStream();
            BackupOpenError error = BackupContainer.TryOpenWithKey(source, destination, Key);
            plaintext = destination.ToArray();
            return error;
        }

        /// <summary>Proves a password backup round trips every required plaintext size.</summary>
        [Theory]
        [InlineData(0)]
        [InlineData(1)]
        [InlineData(65535)]
        [InlineData(65536)]
        [InlineData(65537)]
        [InlineData(1000000)]
        public void Seal_TryOpenWithPassword_RoundTrips(int size)
        {
            // Arrange
            byte[] expected = Sequence(size);

            // Act
            byte[] sealedBackup = SealWithPassword(expected);
            BackupOpenError error = OpenWithPassword(sealedBackup, out byte[] actual);

            // Assert
            Assert.Equal(BackupOpenError.None, error);
            Assert.Equal(expected, actual);
        }

        /// <summary>Proves a raw key backup round trips every required plaintext size.</summary>
        [Theory]
        [InlineData(0)]
        [InlineData(1)]
        [InlineData(65535)]
        [InlineData(65536)]
        [InlineData(65537)]
        [InlineData(1000000)]
        public void SealWithKey_TryOpenWithKey_RoundTrips(int size)
        {
            // Arrange
            byte[] expected = Sequence(size);

            // Act
            byte[] sealedBackup = SealWithKey(expected);
            BackupOpenError error = OpenWithKey(sealedBackup, out byte[] actual);

            // Assert
            Assert.Equal(BackupOpenError.None, error);
            Assert.Equal(expected, actual);
        }

        /// <summary>Proves cutting the file at every segment boundary returns Truncated.</summary>
        [Fact]
        public void TryOpen_TruncatedAtSegmentBoundaries_ReturnsTruncated()
        {
            // Arrange
            byte[] sealedBackup = SealWithKey(Sequence(100000));
            int firstSegmentEnd = BackupContainer.HeaderLength + (int)BackupContainer.DefaultSegmentSize + BackupContainer.TagLength;

            // Act
            BackupOpenError atHeader = OpenWithKey(sealedBackup.AsSpan(0, BackupContainer.HeaderLength).ToArray(), out _);
            BackupOpenError afterFirst = OpenWithKey(sealedBackup.AsSpan(0, firstSegmentEnd).ToArray(), out _);

            // Assert
            Assert.Equal(BackupOpenError.Truncated, atHeader);
            Assert.Equal(BackupOpenError.Truncated, afterFirst);
        }

        /// <summary>Proves removing the final segment returns Truncated and writes nothing.</summary>
        [Fact]
        public void TryOpen_LastSegmentRemoved_ReturnsTruncated()
        {
            // Arrange
            byte[] sealedBackup = SealWithKey(Sequence(70000));
            int firstSegmentEnd = BackupContainer.HeaderLength + (int)BackupContainer.DefaultSegmentSize + BackupContainer.TagLength;
            byte[] withoutLast = sealedBackup.AsSpan(0, firstSegmentEnd).ToArray();

            // Act
            BackupOpenError error = OpenWithKey(withoutLast, out byte[] plaintext);

            // Assert
            Assert.Equal(BackupOpenError.Truncated, error);
            Assert.Equal((int)BackupContainer.DefaultSegmentSize, plaintext.Length);
        }

        /// <summary>Proves one appended byte returns TrailingData and writes no plaintext.</summary>
        [Fact]
        public void TryOpen_AppendedByte_ReturnsTrailingData()
        {
            // Arrange
            byte[] sealedBackup = SealWithKey(Sequence((int)BackupContainer.DefaultSegmentSize));
            byte[] appended = new byte[sealedBackup.Length + 1];
            sealedBackup.CopyTo(appended, 0);

            // Act
            BackupOpenError error = OpenWithKey(appended, out byte[] plaintext);

            // Assert
            Assert.Equal(BackupOpenError.TrailingData, error);
            Assert.Equal((int)BackupContainer.DefaultSegmentSize, plaintext.Length);
        }

        /// <summary>Proves changing one bit anywhere in a backup is refused and writes no unauthenticated plaintext.</summary>
        [Fact]
        public void TryOpen_AnySingleBitFlip_ReturnsErrorAndWritesNoPlaintext()
        {
            // Arrange
            byte[] sealedBackup = SealWithKey(Sequence(10));
            int failures = 0;

            // Act
            for (int position = 0; position < sealedBackup.Length; position++)
            {
                for (int bit = 0; bit < 8; bit++)
                {
                    byte[] changed = sealedBackup.AsSpan().ToArray();
                    changed[position] ^= (byte)(1 << bit);
                    BackupOpenError error = OpenWithKey(changed, out byte[] plaintext);
                    bool refused = error == BackupOpenError.AuthFailed || error == BackupOpenError.Malformed || error == BackupOpenError.UnsupportedFormat;
                    if (refused == false || plaintext.Length != 0)
                    {
                        failures++;
                    }
                }
            }

            // Assert
            Assert.Equal(0, failures);
        }

        /// <summary>Proves swapping the two segments returns AuthFailed and writes no plaintext.</summary>
        [Fact]
        public void TryOpen_SwappedSegments_ReturnsAuthFailed()
        {
            // Arrange
            byte[] sealedBackup = SealWithKey(Sequence(100000));
            int firstSegmentSize = (int)BackupContainer.DefaultSegmentSize + BackupContainer.TagLength;
            int firstOffset = BackupContainer.HeaderLength;
            int secondOffset = firstOffset + firstSegmentSize;
            int secondSegmentSize = sealedBackup.Length - secondOffset;
            byte[] swapped = new byte[sealedBackup.Length];
            sealedBackup.AsSpan(0, firstOffset).CopyTo(swapped);
            sealedBackup.AsSpan(secondOffset).CopyTo(swapped.AsSpan(firstOffset));
            sealedBackup.AsSpan(firstOffset, firstSegmentSize).CopyTo(swapped.AsSpan(firstOffset + secondSegmentSize));

            // Act
            BackupOpenError error = OpenWithKey(swapped, out byte[] plaintext);

            // Assert
            Assert.Equal(BackupOpenError.AuthFailed, error);
            Assert.Empty(plaintext);
        }

        /// <summary>Proves a wrong password returns AuthFailed and writes no plaintext.</summary>
        [Fact]
        public void TryOpen_WrongPassword_ReturnsAuthFailed()
        {
            // Arrange
            byte[] sealedBackup = SealWithPassword(Sequence(5000));
            using MemoryStream source = new MemoryStream(sealedBackup, false);
            using MemoryStream destination = new MemoryStream();

            // Act
            BackupOpenError error = BackupContainer.TryOpen(source, destination, "wrong-password");

            // Assert
            Assert.Equal(BackupOpenError.AuthFailed, error);
            Assert.Equal(0, destination.Length);
        }

        /// <summary>Proves a segment size of 4095 or 1048577 in the header returns Malformed.</summary>
        [Fact]
        public void TryOpen_SegmentSizeOutOfRange_ReturnsMalformed()
        {
            // Arrange
            byte[] sealedBackup = SealWithKey(Sequence(100));
            byte[] tooSmall = sealedBackup.AsSpan().ToArray();
            byte[] tooLarge = sealedBackup.AsSpan().ToArray();
            BinaryPrimitives.WriteUInt32BigEndian(tooSmall.AsSpan(29, 4), 4095);
            BinaryPrimitives.WriteUInt32BigEndian(tooLarge.AsSpan(29, 4), 1048577);

            // Act
            BackupOpenError small = OpenWithKey(tooSmall, out _);
            BackupOpenError large = OpenWithKey(tooLarge, out _);

            // Assert
            Assert.Equal(BackupOpenError.Malformed, small);
            Assert.Equal(BackupOpenError.Malformed, large);
        }

        /// <summary>Proves LookLikeBackup recognizes the magic and refuses anything shorter or different.</summary>
        [Fact]
        public void LooksLikeBackup_Magic_ReturnsTrue()
        {
            // Arrange
            byte[] sealedBackup = SealWithKey(Sequence(1));

            // Act
            bool magic = BackupContainer.LooksLikeBackup(sealedBackup);
            bool shortInput = BackupContainer.LooksLikeBackup(sealedBackup.AsSpan(0, 3));
            bool notMagic = BackupContainer.LooksLikeBackup(new byte[] { 0x41, 0x41, 0x42, 0x4C });

            // Assert
            Assert.True(magic);
            Assert.False(shortInput);
            Assert.False(notMagic);
        }

        /// <summary>
        /// Proves the committed vector in <c>Own/backup-container.json</c> reproduces the sealed bytes byte for byte and
        /// opens to its plaintext.
        /// </summary>
        [Fact]
        public void SealWithRandomness_OwnVector_MatchesBytesAndOpens()
        {
            // Arrange
            OwnVectors.WriteAll();
            using JsonDocument document = TestVectors.Load("Own", "backup-container.json");
            JsonElement root = document.RootElement;
            string passphrase = root.GetProperty("passphrase").GetString()!;
            byte[] plaintext = TestVectors.FromHex(root.GetProperty("plaintext").GetString()!);
            byte[] salt = TestVectors.FromHex(root.GetProperty("salt").GetString()!);
            byte[] noncePrefix = TestVectors.FromHex(root.GetProperty("noncePrefix").GetString()!);
            uint segmentSize = (uint)root.GetProperty("segmentSize").GetInt64();
            byte[] expected = TestVectors.FromHex(root.GetProperty("sealed").GetString()!);

            // Act
            byte[] actual = BackupContainer.SealWithRandomness(passphrase, plaintext, salt, noncePrefix, segmentSize);
            using MemoryStream source = new MemoryStream(expected, false);
            using MemoryStream destination = new MemoryStream();
            BackupOpenError error = BackupContainer.TryOpen(source, destination, passphrase);

            // Assert
            Assert.Equal(expected, actual);
            Assert.Equal(BackupOpenError.None, error);
            Assert.Equal(plaintext, destination.ToArray());
        }
    }
}
