// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Text;
using AnointedAutomation.Voice;
using AnointedAutomation.Voice.Chat;
using Xunit;

namespace AnointedAutomation.Voice.Tests
{
    /// <summary>Chat device ids and relay tokens: shape, uniqueness, claims and refusals.</summary>
    public sealed class ChatDeviceTokensTests
    {
        private static readonly byte[] TokenSecret = Encoding.UTF8.GetBytes("chat-device-token-secret-0123456789");
        private static readonly DateTimeOffset IssuedAt = new DateTimeOffset(2026, 12, 8, 12, 0, 0, TimeSpan.Zero);

        /// <summary>Every device id that must be refused: null, empty, a wrong length, padding and the standard base64 characters.</summary>
        public static IEnumerable<object?[]> InvalidDeviceIds()
        {
            yield return new object?[] { null };
            yield return new object?[] { string.Empty };
            yield return new object?[] { new string('a', ChatDeviceTokens.DeviceIdLength - 1) };
            yield return new object?[] { new string('a', ChatDeviceTokens.DeviceIdLength + 1) };
            yield return new object?[] { new string('a', ChatDeviceTokens.DeviceIdLength - 1) + "=" };
            yield return new object?[] { new string('a', ChatDeviceTokens.DeviceIdLength - 1) + "+" };
            yield return new object?[] { new string('a', ChatDeviceTokens.DeviceIdLength - 1) + "/" };
        }

        /// <summary>Account subjects the relay token issuer must refuse: one with a space and one longer than any voice id.</summary>
        public static IEnumerable<object?[]> InvalidSubjects()
        {
            yield return new object?[] { "account with space" };
            yield return new object?[] { new string('a', VoiceProtocol.MaxIdLength + 1) };
        }

        /// <summary>Proves that a generated device id has the 22 character base64url shape the relay and validator accept.</summary>
        [Fact]
        public void NewDeviceId_OneCall_ReturnsTwentyTwoCharactersTheValidatorAccepts()
        {
            // Act
            string deviceId = ChatDeviceTokens.NewDeviceId();

            // Assert
            Assert.Equal(ChatDeviceTokens.DeviceIdLength, deviceId.Length);
            Assert.True(ChatDeviceTokens.IsValidDeviceId(deviceId));
        }

        /// <summary>Proves that 10,000 generated device ids are all different, so a fresh installation cannot collide with another one.</summary>
        [Fact]
        public void NewDeviceId_TenThousandCalls_ReturnsTenThousandDistinctIds()
        {
            // Arrange
            HashSet<string> ids = new HashSet<string>(StringComparer.Ordinal);

            // Act
            for (int i = 0; i < 10000; i++)
            {
                ids.Add(ChatDeviceTokens.NewDeviceId());
            }

            // Assert
            Assert.Equal(10000, ids.Count);
        }

        /// <summary>Proves that the device id rule is exactly 22 characters of the unpadded base64url alphabet, so null, empty, another length and padding characters are refused.</summary>
        [Theory]
        [MemberData(nameof(InvalidDeviceIds))]
        public void IsValidDeviceId_InvalidValue_ReturnsFalse(string? deviceId)
        {
            // Act
            bool valid = ChatDeviceTokens.IsValidDeviceId(deviceId);

            // Assert
            Assert.False(valid);
        }

        /// <summary>Proves that the token minted for one account and one device validates at 299 seconds with those claims and is expired at 301 seconds.</summary>
        [Fact]
        public void IssueRelayToken_ValidSubjectAndDevice_ExpiresAfterThreeHundredSeconds()
        {
            // Arrange
            string deviceId = ChatDeviceTokens.NewDeviceId();
            VoiceTokenIssuer issuer = new VoiceTokenIssuer(TokenSecret);
            VoiceTokenValidator validator = new VoiceTokenValidator(TokenSecret);
            string token = ChatDeviceTokens.IssueRelayToken(issuer, "account:1", deviceId, IssuedAt);

            // Act
            VoiceToken? claims;
            VoiceTokenError atTwoHundredNinetyNine = validator.Validate(token, IssuedAt.AddSeconds(299), out claims);
            VoiceToken valid = Assert.IsType<VoiceToken>(claims);
            VoiceToken? expiredClaims;
            VoiceTokenError atThreeHundredOne = validator.Validate(token, IssuedAt.AddSeconds(301), out expiredClaims);

            // Assert
            Assert.Equal(VoiceTokenError.None, atTwoHundredNinetyNine);
            Assert.Equal("account:1", valid.UserId);
            Assert.Equal(deviceId, valid.RoomId);
            Assert.Equal(VoiceTokenError.Expired, atThreeHundredOne);
            Assert.Null(expiredClaims);
        }

        /// <summary>Proves that an account subject the voice id rule cannot carry is refused instead of minting a token that would fail at the relay.</summary>
        [Theory]
        [MemberData(nameof(InvalidSubjects))]
        public void IssueRelayToken_InvalidSubject_ThrowsArgumentException(string accountSubject)
        {
            // Arrange
            VoiceTokenIssuer issuer = new VoiceTokenIssuer(TokenSecret);
            string deviceId = ChatDeviceTokens.NewDeviceId();

            // Act and assert
            Assert.Throws<ArgumentException>(() => ChatDeviceTokens.IssueRelayToken(issuer, accountSubject, deviceId, IssuedAt));
        }

        /// <summary>Proves that a device id the relay would refuse can never be sealed into a relay token.</summary>
        [Theory]
        [MemberData(nameof(InvalidDeviceIds))]
        public void IssueRelayToken_InvalidDeviceId_ThrowsArgumentException(string? deviceId)
        {
            // Arrange
            VoiceTokenIssuer issuer = new VoiceTokenIssuer(TokenSecret);

            // Act and assert
            Assert.Throws<ArgumentException>(() => ChatDeviceTokens.IssueRelayToken(issuer, "account:1", deviceId!, IssuedAt));
        }

        /// <summary>Proves that minting without an issuer fails early instead of producing an unsigned or unverifiable token.</summary>
        [Fact]
        public void IssueRelayToken_NullIssuer_ThrowsArgumentNullException()
        {
            // Arrange
            string deviceId = ChatDeviceTokens.NewDeviceId();

            // Act and assert
            Assert.Throws<ArgumentNullException>(() => ChatDeviceTokens.IssueRelayToken(null!, "account:1", deviceId, IssuedAt));
        }
    }
}
