// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Text.Json;
using AnointedAutomation.Cryptography;
using Xunit;

namespace AnointedAutomation.Cryptography.Tests
{
    /// <summary>Proves safety numbers are symmetric and change with either key, and contact codes format and check correctly.</summary>
    public class IdentityVerificationTests
    {
        private static byte[] Fill(byte value, int length)
        {
            byte[] bytes = new byte[length];
            for (int index = 0; index < length; index++)
            {
                bytes[index] = value;
            }

            return bytes;
        }

        private static byte[] PublicKeyFromSeed(byte seed)
        {
            byte[] publicKey = new byte[32];
            Ed25519.PublicKeyFromSeed(Fill(seed, 32), publicKey);
            return publicKey;
        }

        /// <summary>Proves swapping the two parties gives the same 71 character safety number.</summary>
        [Fact]
        public void SafetyNumber_SwappedParties_IsSymmetricAndSeventyOneCharacters()
        {
            // Arrange
            byte[] keyA = PublicKeyFromSeed(0x01);
            byte[] keyB = PublicKeyFromSeed(0x02);

            // Act
            string forward = IdentityVerification.SafetyNumber(keyA, "user-a", keyB, "user-b");
            string reverse = IdentityVerification.SafetyNumber(keyB, "user-b", keyA, "user-a");

            // Assert
            Assert.Equal(71, forward.Length);
            Assert.Equal(forward, reverse);
        }

        /// <summary>Proves changing one bit of either key changes the number.</summary>
        [Fact]
        public void SafetyNumber_OneBitKeyChange_ChangesNumber()
        {
            // Arrange
            byte[] keyA = PublicKeyFromSeed(0x01);
            byte[] keyB = PublicKeyFromSeed(0x02);
            byte[] changedA = keyA.AsSpan().ToArray();
            byte[] changedB = keyB.AsSpan().ToArray();
            changedA[0] ^= 0x01;
            changedB[0] ^= 0x01;
            string baseline = IdentityVerification.SafetyNumber(keyA, "user-a", keyB, "user-b");

            // Act
            string otherA = IdentityVerification.SafetyNumber(changedA, "user-a", keyB, "user-b");
            string otherB = IdentityVerification.SafetyNumber(keyA, "user-a", changedB, "user-b");

            // Assert
            Assert.NotEqual(baseline, otherA);
            Assert.NotEqual(baseline, otherB);
        }

        /// <summary>Proves equal identity keys are refused because the comparison would be ambiguous.</summary>
        [Fact]
        public void SafetyNumber_EqualKeys_Throws()
        {
            // Arrange
            byte[] key = PublicKeyFromSeed(0x01);

            // Act / Assert
            Assert.Throws<ArgumentException>(() => IdentityVerification.SafetyNumber(key, "user-a", key, "user-b"));
        }

        /// <summary>Proves a contact code is 40 characters, formats as eight groups of five and checks in any case and spacing.</summary>
        [Fact]
        public void ContactCode_FormatAndCheck_AcceptsCaseSpacesAndDashes()
        {
            // Arrange
            List<byte[]> keys = new List<byte[]> { Fill(0x01, 32), Fill(0x02, 32) };
            string code = IdentityVerification.ContactCode("user-1", keys);
            string formatted = IdentityVerification.FormatContactCode(code);
            string sloppy = formatted.ToLowerInvariant().Replace("-", " - ");

            // Act
            string[] groups = formatted.Split('-');
            bool accepted = IdentityVerification.CheckContactCode("user-1", keys, sloppy);

            // Assert
            Assert.Equal(40, code.Length);
            Assert.Equal(8, groups.Length);
            foreach (string group in groups)
            {
                Assert.Equal(5, group.Length);
            }
            Assert.True(accepted);
        }

        /// <summary>Proves a one character change is rejected, adding a device key changes the code and key order does not.</summary>
        [Fact]
        public void ContactCode_Changes_AreDetected()
        {
            // Arrange
            byte[] first = Fill(0x01, 32);
            byte[] second = Fill(0x02, 32);
            List<byte[]> keys = new List<byte[]> { first, second };
            List<byte[]> reversed = new List<byte[]> { second, first };
            List<byte[]> withThird = new List<byte[]> { first, second, Fill(0x03, 32) };
            string code = IdentityVerification.ContactCode("user-1", keys);
            char replacement = code[0] == 'A' ? 'B' : 'A';
            string changed = replacement + code.Substring(1);

            // Act
            bool wrong = IdentityVerification.CheckContactCode("user-1", keys, changed);
            bool wrongUser = IdentityVerification.CheckContactCode("user-2", keys, code);
            string reordered = IdentityVerification.ContactCode("user-1", reversed);
            string added = IdentityVerification.ContactCode("user-1", withThird);

            // Assert
            Assert.False(wrong);
            Assert.False(wrongUser);
            Assert.Equal(code, reordered);
            Assert.NotEqual(code, added);
        }

        /// <summary>Proves a key that is not 32 bytes and an empty key list are refused.</summary>
        [Fact]
        public void ContactCode_InvalidKeys_Throw()
        {
            // Arrange
            List<byte[]> shortKey = new List<byte[]> { Fill(0x01, 31) };
            List<byte[]> empty = new List<byte[]>();

            // Act / Assert
            Assert.Throws<ArgumentException>(() => IdentityVerification.ContactCode("user-1", shortKey));
            Assert.Throws<ArgumentException>(() => IdentityVerification.ContactCode("user-1", empty));
        }

        /// <summary>
        /// Proves the committed vector in <c>Own/safety-number.json</c> reproduces the safety number.
        /// </summary>
        [Fact]
        public void SafetyNumber_OwnVector_MatchesExpectedString()
        {
            // Arrange
            OwnVectors.WriteAll();
            using JsonDocument document = TestVectors.Load("Own", "safety-number.json");
            JsonElement root = document.RootElement;
            byte[] keyA = TestVectors.FromHex(root.GetProperty("identityKeyA").GetString()!);
            string userIdA = root.GetProperty("userIdA").GetString()!;
            byte[] keyB = TestVectors.FromHex(root.GetProperty("identityKeyB").GetString()!);
            string userIdB = root.GetProperty("userIdB").GetString()!;
            string expected = root.GetProperty("safetyNumber").GetString()!;

            // Act
            string actual = IdentityVerification.SafetyNumber(keyA, userIdA, keyB, userIdB);

            // Assert
            Assert.Equal(expected, actual);
        }

        /// <summary>
        /// Proves the committed vector in <c>Own/contact-code.json</c> reproduces the contact code from its key list.
        /// </summary>
        [Fact]
        public void ContactCode_OwnVector_MatchesExpectedString()
        {
            // Arrange
            OwnVectors.WriteAll();
            using JsonDocument document = TestVectors.Load("Own", "contact-code.json");
            JsonElement root = document.RootElement;
            string userId = root.GetProperty("userId").GetString()!;
            List<byte[]> keys = new List<byte[]>();
            foreach (JsonElement element in root.GetProperty("deviceIdentityKeys").EnumerateArray())
            {
                keys.Add(TestVectors.FromHex(element.GetString()!));
            }

            string expected = root.GetProperty("contactCode").GetString()!;

            // Act
            string actual = IdentityVerification.ContactCode(userId, keys);

            // Assert
            Assert.Equal(expected, actual);
        }
    }
}
