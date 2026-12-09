// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Linq;
using Xunit;

namespace AnointedAutomation.Cryptography.Tests
{
    /// <summary>
    /// Proves the password protected recovery backup: the format, salt and nonce header, the round trip, and every
    /// tampering case the format must reject with false rather than an exception.
    /// </summary>
    public class RecoveryBackupTests
    {
        /// <summary>
        /// Proves that a sealed backup starts with format 0x01 and a 16 byte salt, and opens to the original content.
        /// </summary>
        [Fact]
        public void SealThenOpen_RoundTripsAndWritesFormatAndSalt()
        {
            // Arrange
            byte[] content = TestVectors.FromHex("00112233445566778899");

            // Act
            byte[] sealedBackup = RecoveryBackup.Seal("correct horse battery staple", content);
            bool opened = RecoveryBackup.TryOpen("correct horse battery staple", sealedBackup, out byte[] actual);

            // Assert
            Assert.Equal(RecoveryBackup.Format, sealedBackup[0]);
            Assert.Equal(content.Length + 1 + RecoveryBackup.SaltLength + 12 + 16, sealedBackup.Length);
            Assert.True(opened);
            Assert.Equal(content, actual);
        }

        /// <summary>
        /// Proves that a wrong password and an unknown format byte both return false.
        /// </summary>
        [Fact]
        public void TryOpen_WrongPasswordOrFormat_ReturnsFalse()
        {
            // Arrange
            byte[] sealedBackup = RecoveryBackup.Seal("password one", TestVectors.FromHex("0102"));
            byte[] unknownFormat = sealedBackup.ToArray();
            unknownFormat[0] = 0x02;

            // Act
            bool wrongPassword = RecoveryBackup.TryOpen("password two", sealedBackup, out _);
            bool wrongFormat = RecoveryBackup.TryOpen("password one", unknownFormat, out _);

            // Assert
            Assert.False(wrongPassword);
            Assert.False(wrongFormat);
        }

        /// <summary>
        /// Proves that changing any single byte of a sealed backup makes it fail to open.
        /// </summary>
        [Fact]
        public void TryOpen_ChangedByteInEveryPosition_ReturnsFalse()
        {
            // Arrange
            byte[] sealedBackup = RecoveryBackup.Seal("password", TestVectors.FromHex("00"));
            int failures = 0;

            // Act
            for (int position = 0; position < sealedBackup.Length; position++)
            {
                byte[] changed = sealedBackup.ToArray();
                changed[position] ^= 0x01;
                if (RecoveryBackup.TryOpen("password", changed, out _))
                {
                    failures++;
                }
            }

            // Assert
            Assert.Equal(0, failures);
        }

        /// <summary>
        /// Proves that a truncated backup and an empty password return false instead of throwing.
        /// </summary>
        [Fact]
        public void TryOpen_TruncatedOrEmptyPassword_ReturnsFalse()
        {
            // Arrange
            byte[] sealedBackup = RecoveryBackup.Seal("password", TestVectors.FromHex("01020304"));

            // Act
            bool tooShort = RecoveryBackup.TryOpen("password", sealedBackup.AsSpan(0, sealedBackup.Length - 1), out _);
            bool emptyPassword = RecoveryBackup.TryOpen(string.Empty, sealedBackup, out _);
            bool nullPassword = RecoveryBackup.TryOpen((string)null!, sealedBackup, out _);
            bool emptyInput = RecoveryBackup.TryOpen("password", ReadOnlySpan<byte>.Empty, out _);

            // Assert
            Assert.False(tooShort);
            Assert.False(emptyPassword);
            Assert.False(nullPassword);
            Assert.False(emptyInput);
        }

        /// <summary>
        /// Proves that the committed recovery backup vector in <c>Own/recovery-backup.json</c> matches byte for byte
        /// and opens to the stored content.
        /// </summary>
        [Fact]
        public void SealWithSalt_OwnVector_MatchesExpectedBytesAndOpens()
        {
            // Arrange
            OwnVectors.WriteAll();
            using System.Text.Json.JsonDocument document = TestVectors.Load("Own", "recovery-backup.json");
            System.Text.Json.JsonElement root = document.RootElement;
            string passphrase = root.GetProperty("passphrase").GetString()!;
            byte[] plaintext = TestVectors.FromHex(root.GetProperty("plaintext").GetString()!);
            byte[] salt = TestVectors.FromHex(root.GetProperty("salt").GetString()!);
            byte[] nonce = TestVectors.FromHex(root.GetProperty("nonce").GetString()!);
            byte[] expected = TestVectors.FromHex(root.GetProperty("sealed").GetString()!);

            // Act
            byte[] actual = RecoveryBackup.SealWithSalt(passphrase, salt, nonce, plaintext);
            bool opened = RecoveryBackup.TryOpen(passphrase, expected, out byte[] content);

            // Assert
            Assert.Equal(expected, actual);
            Assert.True(opened);
            Assert.Equal(plaintext, content);
        }
    }
}
