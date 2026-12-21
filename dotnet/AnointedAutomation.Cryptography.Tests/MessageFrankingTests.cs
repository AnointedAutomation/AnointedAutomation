// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Security.Cryptography;
using System.Text;
using AnointedAutomation.Cryptography;
using Xunit;

namespace AnointedAutomation.Cryptography.Tests
{
    /// <summary>
    /// Proves the franking contract the relay relies on: sealed content that opens to the sender key and message, a
    /// labelled commitment, a relay metadata stamp and a verification that accepts the real report and rejects every
    /// altered field without throwing.
    /// </summary>
    public sealed class MessageFrankingTests
    {
        private static readonly byte[] ServerKey = Fill(0x11, 32);
        private static readonly byte[] Message = Encoding.UTF8.GetBytes("reported message");
        private static readonly byte[] MessageId = Fill(0x33, 16);
        private const long ServerTimeMs = 1700000000000;

        private static byte[] Fill(byte value, int length)
        {
            byte[] bytes = new byte[length];
            for (int index = 0; index < length; index++)
            {
                bytes[index] = value;
            }

            return bytes;
        }

        private static FrankedContent Sealed()
        {
            return MessageFranking.Seal(Message);
        }

        private static byte[] Stamp(FrankedContent franked)
        {
            return MessageFranking.ServerStamp(ServerKey, franked.CopyCommitment(), "sender", "device", MessageId, ServerTimeMs);
        }

        /// <summary>Proves two seals of the same message use different random keys and so different commitments.</summary>
        [Fact]
        public void Seal_SameMessageTwice_UsesDifferentKeysAndCommitments()
        {
            // Arrange
            FrankedContent first = Sealed();

            // Act
            FrankedContent second = Sealed();

            // Assert
            Assert.NotEqual(first.CopyContent(), second.CopyContent());
            Assert.NotEqual(first.CopyCommitment(), second.CopyCommitment());
        }

        /// <summary>Proves sealed content is the 32 byte key followed by the message and the commitment is 32 bytes.</summary>
        [Fact]
        public void Seal_Message_ContentIsKeyThenMessage()
        {
            // Arrange
            FrankedContent franked = Sealed();

            // Act
            bool opened = MessageFranking.TryOpen(franked.CopyContent(), out byte[] frankingKey, out byte[] message);

            // Assert
            Assert.True(opened);
            Assert.Equal(MessageFranking.Length + Message.Length, franked.CopyContent().Length);
            Assert.Equal(MessageFranking.Length, franked.CopyCommitment().Length);
            Assert.Equal(franked.CopyContent().AsSpan(0, MessageFranking.Length).ToArray(), frankingKey);
            Assert.Equal(Message, message);
        }

        /// <summary>Proves sealing a fixed key and message reproduces the same content and commitment.</summary>
        [Fact]
        public void SealWithKey_FixedInputs_IsDeterministic()
        {
            // Arrange
            byte[] key = Fill(0x22, 32);

            // Act
            FrankedContent first = MessageFranking.SealWithKey(key, Message);
            FrankedContent second = MessageFranking.SealWithKey(key, Message);

            // Assert
            Assert.Equal(first.CopyContent(), second.CopyContent());
            Assert.Equal(first.CopyCommitment(), second.CopyCommitment());
        }

        /// <summary>Proves content shorter than the 32 byte key returns false instead of throwing.</summary>
        [Fact]
        public void TryOpen_ThirtyOneByteContent_ReturnsFalse()
        {
            // Arrange
            byte[] content = Fill(0x01, 31);

            // Act
            bool opened = MessageFranking.TryOpen(content, out _, out _);

            // Assert
            Assert.False(opened);
        }

        /// <summary>Proves a report with the real key, message and metadata verifies.</summary>
        [Fact]
        public void VerifyReport_ValidReport_ReturnsTrue()
        {
            // Arrange
            FrankedContent franked = Sealed();
            MessageFranking.TryOpen(franked.CopyContent(), out byte[] frankingKey, out byte[] message);

            // Act
            bool valid = MessageFranking.VerifyReport(ServerKey, franked.CopyCommitment(), Stamp(franked), new FrankingMetadata { SenderUserId = "sender", SenderDeviceId = "device", ServerTimeMs = ServerTimeMs }, MessageId, frankingKey, message);

            // Assert
            Assert.True(valid);
        }

        /// <summary>Proves changing the server key, commitment, sender user, device, time, message id, stamp, key or message makes verification fail.</summary>
        [Theory]
        [InlineData("serverKey")]
        [InlineData("user")]
        [InlineData("device")]
        [InlineData("time")]
        [InlineData("id")]
        [InlineData("stamp")]
        [InlineData("commitment")]
        [InlineData("key")]
        [InlineData("message")]
        public void VerifyReport_AnyAlteredField_ReturnsFalse(string field)
        {
            // Arrange
            FrankedContent franked = Sealed();
            MessageFranking.TryOpen(franked.CopyContent(), out byte[] frankingKey, out byte[] message);
            byte[] serverKey = (byte[])ServerKey.Clone();
            byte[] commitment = franked.CopyCommitment();
            byte[] stamp = Stamp(franked);
            string senderUserId = "sender";
            string senderDeviceId = "device";
            long serverTimeMs = ServerTimeMs;
            byte[] messageId = (byte[])MessageId.Clone();
            switch (field)
            {
                case "serverKey":
                    serverKey[0] ^= 0x01;
                    break;
                case "user":
                    senderUserId = "other";
                    break;
                case "device":
                    senderDeviceId = "other";
                    break;
                case "time":
                    serverTimeMs++;
                    break;
                case "id":
                    messageId[0] ^= 0x01;
                    break;
                case "stamp":
                    stamp[0] ^= 0x01;
                    break;
                case "commitment":
                    commitment[0] ^= 0x01;
                    break;
                case "key":
                    frankingKey[0] ^= 0x01;
                    break;
                case "message":
                    message[0] ^= 0x01;
                    break;
            }

            // Act
            bool valid = MessageFranking.VerifyReport(serverKey, commitment, stamp, new FrankingMetadata { SenderUserId = senderUserId, SenderDeviceId = senderDeviceId, ServerTimeMs = serverTimeMs }, messageId, frankingKey, message);

            // Assert
            Assert.False(valid);
        }

        /// <summary>Proves a wrong-length server key, commitment, stamp or key returns false instead of throwing.</summary>
        [Fact]
        public void VerifyReport_ShortInputs_ReturnFalseWithoutThrowing()
        {
            // Arrange
            FrankedContent franked = Sealed();
            MessageFranking.TryOpen(franked.CopyContent(), out byte[] frankingKey, out byte[] message);
            byte[] stamp = Stamp(franked);

            // Act
            bool shortServerKey = MessageFranking.VerifyReport(ServerKey.AsSpan(0, 31), franked.CopyCommitment(), stamp, new FrankingMetadata { SenderUserId = "sender", SenderDeviceId = "device", ServerTimeMs = ServerTimeMs }, MessageId, frankingKey, message);
            bool shortCommitment = MessageFranking.VerifyReport(ServerKey, franked.CopyCommitment().AsSpan(0, 31), stamp, new FrankingMetadata { SenderUserId = "sender", SenderDeviceId = "device", ServerTimeMs = ServerTimeMs }, MessageId, frankingKey, message);
            bool shortStamp = MessageFranking.VerifyReport(ServerKey, franked.CopyCommitment(), stamp.AsSpan(0, 31), new FrankingMetadata { SenderUserId = "sender", SenderDeviceId = "device", ServerTimeMs = ServerTimeMs }, MessageId, frankingKey, message);
            bool shortKey = MessageFranking.VerifyReport(ServerKey, franked.CopyCommitment(), stamp, new FrankingMetadata { SenderUserId = "sender", SenderDeviceId = "device", ServerTimeMs = ServerTimeMs }, MessageId, frankingKey.AsSpan(0, 31), message);

            // Assert
            Assert.False(shortServerKey || shortCommitment || shortStamp || shortKey);
        }

        /// <summary>Proves the relay stamp binds the message id and time, so a report cannot be replayed under another id.</summary>
        [Fact]
        public void ServerStamp_DifferentMessageId_ChangesStamp()
        {
            // Arrange
            FrankedContent franked = Sealed();
            byte[] otherId = (byte[])MessageId.Clone();
            otherId[15] ^= 0x01;

            // Act
            byte[] first = MessageFranking.ServerStamp(ServerKey, franked.CopyCommitment(), "sender", "device", MessageId, ServerTimeMs);
            byte[] second = MessageFranking.ServerStamp(ServerKey, franked.CopyCommitment(), "sender", "device", otherId, ServerTimeMs);

            // Assert
            Assert.NotEqual(first, second);
        }

        /// <summary>Proves a server key that is not 32 bytes is rejected when stamping.</summary>
        [Fact]
        public void ServerStamp_ShortServerKey_Throws()
        {
            // Arrange
            byte[] shortKey = new byte[16];
            FrankedContent franked = Sealed();

            // Act / Assert
            Assert.Throws<ArgumentException>(() => MessageFranking.ServerStamp(shortKey, franked.CopyCommitment(), "sender", "device", MessageId, 1));
        }

        /// <summary>
        /// Proves the committed franking vector in <c>Own/franking.json</c> reproduces its content, commitment and stamp
        /// byte for byte, opens to its key and message, and verifies as a report.
        /// </summary>
        [Fact]
        public void Seal_OwnVector_MatchesExpectedBytesAndVerifies()
        {
            // Arrange
            OwnVectors.WriteAll();
            using System.Text.Json.JsonDocument document = TestVectors.Load("Own", "franking.json");
            System.Text.Json.JsonElement root = document.RootElement;
            byte[] frankingKey = TestVectors.FromHex(root.GetProperty("frankingKey").GetString()!);
            byte[] message = TestVectors.FromHex(root.GetProperty("message").GetString()!);
            byte[] serverKey = TestVectors.FromHex(root.GetProperty("serverKey").GetString()!);
            string senderUserId = root.GetProperty("senderUserId").GetString()!;
            string senderDeviceId = root.GetProperty("senderDeviceId").GetString()!;
            byte[] messageId = TestVectors.FromHex(root.GetProperty("messageId").GetString()!);
            long serverTimeMs = root.GetProperty("serverTimeMs").GetInt64();
            byte[] expectedContent = TestVectors.FromHex(root.GetProperty("content").GetString()!);
            byte[] expectedCommitment = TestVectors.FromHex(root.GetProperty("commitment").GetString()!);
            byte[] expectedStamp = TestVectors.FromHex(root.GetProperty("stamp").GetString()!);

            // Act
            FrankedContent actual = MessageFranking.SealWithKey(frankingKey, message);
            byte[] actualStamp = MessageFranking.ServerStamp(serverKey, actual.CopyCommitment(), senderUserId, senderDeviceId, messageId, serverTimeMs);
            bool opened = MessageFranking.TryOpen(expectedContent, out byte[] openedKey, out byte[] openedMessage);
            bool verified = MessageFranking.VerifyReport(serverKey, expectedCommitment, expectedStamp, new FrankingMetadata { SenderUserId = senderUserId, SenderDeviceId = senderDeviceId, ServerTimeMs = serverTimeMs }, messageId, openedKey, openedMessage);

            // Assert
            Assert.Equal(expectedContent, actual.CopyContent());
            Assert.Equal(expectedCommitment, actual.CopyCommitment());
            Assert.Equal(expectedStamp, actualStamp);
            Assert.True(opened);
            Assert.True(verified);
        }
    }
}
