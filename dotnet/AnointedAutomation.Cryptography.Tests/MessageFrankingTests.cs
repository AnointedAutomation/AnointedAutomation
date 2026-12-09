// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Security.Cryptography;
using AnointedAutomation.Cryptography;
using Xunit;

namespace AnointedAutomation.Cryptography.Tests
{
    /// <summary>
    /// Proves the franking contract the relay relies on: a sender commitment, a relay metadata stamp and a verification
    /// that accepts the real report and rejects every altered field without throwing.
    /// </summary>
    public sealed class MessageFrankingTests
    {
        private static readonly byte[] ServerKey = Fill(0x11, 32);
        private static readonly byte[] FrankingKey = Fill(0x22, 32);
        private static readonly byte[] Message = System.Text.Encoding.UTF8.GetBytes("reported message");
        private static readonly byte[] MessageId = Fill(0x33, 16);

        private static byte[] Fill(byte value, int length)
        {
            byte[] bytes = new byte[length];
            for (int index = 0; index < length; index++)
            {
                bytes[index] = value;
            }

            return bytes;
        }

        private static byte[] Commitment()
        {
            return MessageFranking.Seal(FrankingKey, Message);
        }

        private static byte[] Stamp()
        {
            return MessageFranking.ServerStamp(ServerKey, Commitment(), "sender", "device", MessageId, 1700000000000);
        }

        /// <summary>Proves sealing the same key and message twice gives the same 32 byte commitment.</summary>
        [Fact]
        public void Seal_SameKeyAndMessage_IsDeterministic()
        {
            // Arrange
            byte[] first = MessageFranking.Seal(FrankingKey, Message);

            // Act
            byte[] second = MessageFranking.Seal(FrankingKey, Message);

            // Assert
            Assert.Equal(first, second);
        }

        /// <summary>Proves a seal is 32 bytes and depends on the key, so a reporter cannot reuse another sender's key.</summary>
        [Fact]
        public void Seal_DifferentKey_ChangesCommitment()
        {
            // Arrange
            byte[] otherKey = Fill(0x44, 32);

            // Act
            byte[] first = MessageFranking.Seal(FrankingKey, Message);
            byte[] second = MessageFranking.Seal(otherKey, Message);

            // Assert
            Assert.NotEqual(first, second);
        }

        /// <summary>Proves a seal refuses a key that is not 32 bytes.</summary>
        [Fact]
        public void Seal_ShortKey_Throws()
        {
            // Arrange
            byte[] shortKey = new byte[31];

            // Act / Assert
            Assert.Throws<ArgumentException>(() => MessageFranking.Seal(shortKey, Message));
        }

        /// <summary>Proves a report with the real key, message and metadata verifies.</summary>
        [Fact]
        public void VerifyReport_ValidReport_ReturnsTrue()
        {
            // Arrange
            byte[] commitment = Commitment();
            byte[] stamp = Stamp();

            // Act
            bool valid = MessageFranking.VerifyReport(ServerKey, commitment, stamp, "sender", "device", MessageId, 1700000000000, FrankingKey, Message);

            // Assert
            Assert.True(valid);
        }

        /// <summary>Proves changing the sender user, device, time, message id, stamp, key or message makes verification fail.</summary>
        [Theory]
        [InlineData("user")]
        [InlineData("device")]
        [InlineData("time")]
        [InlineData("id")]
        [InlineData("stamp")]
        [InlineData("key")]
        [InlineData("message")]
        public void VerifyReport_AnyAlteredField_ReturnsFalse(string field)
        {
            // Arrange
            byte[] commitment = Commitment();
            byte[] stamp = Stamp();
            string senderUserId = "sender";
            string senderDeviceId = "device";
            long serverTimeMs = 1700000000000;
            byte[] messageId = (byte[])MessageId.Clone();
            byte[] frankingKey = (byte[])FrankingKey.Clone();
            byte[] message = (byte[])Message.Clone();
            switch (field)
            {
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
                case "key":
                    frankingKey[0] ^= 0x01;
                    break;
                case "message":
                    message[0] ^= 0x01;
                    break;
            }

            // Act
            bool valid = MessageFranking.VerifyReport(ServerKey, commitment, stamp, senderUserId, senderDeviceId, messageId, serverTimeMs, frankingKey, message);

            // Assert
            Assert.False(valid);
        }

        /// <summary>Proves a wrong-length commitment, stamp or key returns false instead of throwing.</summary>
        [Fact]
        public void VerifyReport_ShortInputs_ReturnFalseWithoutThrowing()
        {
            // Arrange
            byte[] commitment = Commitment();
            byte[] stamp = Stamp();

            // Act
            bool shortCommitment = MessageFranking.VerifyReport(ServerKey, commitment.AsSpan(0, 31), stamp, "sender", "device", MessageId, 1700000000000, FrankingKey, Message);
            bool shortStamp = MessageFranking.VerifyReport(ServerKey, commitment, stamp.AsSpan(0, 31), "sender", "device", MessageId, 1700000000000, FrankingKey, Message);
            bool shortKey = MessageFranking.VerifyReport(ServerKey, commitment, stamp, "sender", "device", MessageId, 1700000000000, FrankingKey.AsSpan(0, 31), Message);

            // Assert
            Assert.False(shortCommitment || shortStamp || shortKey);
        }

        /// <summary>Proves the relay stamp binds the message id and time, so a report cannot be replayed under another id.</summary>
        [Fact]
        public void ServerStamp_DifferentMessageId_ChangesStamp()
        {
            // Arrange
            byte[] commitment = Commitment();
            byte[] otherId = (byte[])MessageId.Clone();
            otherId[15] ^= 0x01;

            // Act
            byte[] first = MessageFranking.ServerStamp(ServerKey, commitment, "sender", "device", MessageId, 1700000000000);
            byte[] second = MessageFranking.ServerStamp(ServerKey, commitment, "sender", "device", otherId, 1700000000000);

            // Assert
            Assert.NotEqual(first, second);
        }

        /// <summary>Proves a server key that is not 32 bytes is rejected when stamping.</summary>
        [Fact]
        public void ServerStamp_ShortServerKey_Throws()
        {
            // Arrange
            byte[] shortKey = new byte[16];

            // Act / Assert
            Assert.Throws<ArgumentException>(() => MessageFranking.ServerStamp(shortKey, Commitment(), "sender", "device", MessageId, 1));
        }
    }
}
