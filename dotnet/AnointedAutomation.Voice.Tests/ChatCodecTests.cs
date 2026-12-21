// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Buffers.Binary;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using AnointedAutomation.Voice.Chat;
using Xunit;

namespace AnointedAutomation.Voice.Tests
{
    /// <summary>Proves each chat payload is read and written in the documented byte layout, and bad input is refused.</summary>
    public sealed class ChatCodecTests
    {

        /// <summary>Proves an acknowledgement must be exactly sixteen bytes.</summary>
        [Fact]
        public void TryReadAck_NotSixteenBytes_ReturnsFalse()
        {
            // Arrange
            byte[] payload = new byte[15];

            // Act
            bool ok = ChatCodec.TryReadAck(payload, out byte[] messageId);

            // Assert
            Assert.False(ok);
            Assert.Empty(messageId);
        }

        /// <summary>Proves a bundle whose one-time prekey count does not match its bytes is refused.</summary>
        [Fact]
        public void TryReadBundle_OtpCountDoesNotMatchPayload_ReturnsFalse()
        {
            // Arrange
            byte[] payload = BundlePayload(2);
            payload[136] = 3;

            // Act
            bool ok = ChatCodec.TryReadBundle(payload, out ChatBundle? bundle);

            // Assert
            Assert.False(ok);
            Assert.Null(bundle);
        }

        /// <summary>Proves a truncated bundle is refused instead of throwing.</summary>
        [Fact]
        public void TryReadBundle_ShortPayload_ReturnsFalse()
        {
            // Arrange
            byte[] payload = new byte[20];

            // Act
            bool ok = ChatCodec.TryReadBundle(payload, out ChatBundle? bundle);

            // Assert
            Assert.False(ok);
            Assert.Null(bundle);
        }

        /// <summary>Proves a published bundle round-trips its identity, registration, signed prekey and one-time prekeys.</summary>
        [Fact]
        public void TryReadBundle_ValidPayload_ReadsEveryField()
        {
            // Arrange
            byte[] payload = BundlePayload(2);

            // Act
            bool ok = ChatCodec.TryReadBundle(payload, out ChatBundle? bundle);

            // Assert
            Assert.True(ok);
            Assert.NotNull(bundle);
            Assert.Equal(7u, bundle.RegistrationId);
            Assert.Equal(8u, bundle.SignedPrekeyId);
            Assert.Equal(2, bundle.OneTimePrekeyIds.Count);
            Assert.Equal(2u, bundle.OneTimePrekeyIds[1]);
            Assert.Equal(Fill(21, 32), bundle.OneTimePrekeyPublicKeys[1]);
        }

        /// <summary>Proves a report payload reads all wire fields and keeps the released message bytes.</summary>
        [Fact]
        public void TryReadReport_ValidPayload_ReadsEveryField()
        {
            // Arrange
            byte[] payload = ReportPayload();

            // Act
            bool ok = ChatCodec.TryReadReport(payload, "reporter", out ChatReport? report);

            // Assert
            Assert.True(ok);
            Assert.NotNull(report);
            Assert.Equal("reporter", report.ReporterUserId);
            Assert.Equal("sender", report.SenderUserId);
            Assert.Equal("device", report.SenderDeviceId);
            Assert.Equal(1700000000000L, report.ServerTimeMs);
            Assert.Equal(Encoding.ASCII.GetBytes("hello"), report.Message.ToArray());
        }

        /// <summary>Proves a send whose recipient id runs past the payload is refused.</summary>
        [Fact]
        public void TryReadSend_TruncatedRecipient_ReturnsFalse()
        {
            // Arrange
            byte[] payload = SendPayload(new[] { "device-a" }, new byte[] { 1 });
            byte[] truncated = payload.AsSpan(0, payload.Length - 3).ToArray();

            // Act
            bool ok = ChatCodec.TryReadSend(truncated, out _, out _, out _, out _);

            // Assert
            Assert.False(ok);
        }

        /// <summary>Proves a send keeps its message id, commitment, recipient ids and envelope bytes unchanged.</summary>
        [Fact]
        public void TryReadSend_TwoRecipients_ReadsIdsAndEnvelope()
        {
            // Arrange
            byte[] envelope = Fill(0xAA, 1000);
            byte[] payload = SendPayload(new[] { "device-a", "device-b" }, envelope);

            // Act
            bool ok = ChatCodec.TryReadSend(payload, out byte[] messageId, out byte[] commitment, out IReadOnlyList<string> recipients, out byte[] readEnvelope);

            // Assert
            Assert.True(ok);
            Assert.Equal(Fill(4, 16), messageId);
            Assert.Equal(Fill(5, 32), commitment);
            Assert.Equal(new[] { "device-a", "device-b" }, recipients.ToArray());
            Assert.Equal(envelope, readEnvelope);
        }

        /// <summary>Proves a bundle result writes the status, device count and optional one-time prekey at the documented offsets.</summary>
        [Fact]
        public void WriteBundleResult_DeviceWithPrekey_WritesExactWireLayout()
        {
            // Arrange
            ChatDeviceBundle device = new ChatDeviceBundle("dev", Fill(1, 32), 7, new ChatSignedPrekey(8, Fill(2, 32), Fill(3, 64)), 9, Fill(4, 32));

            // Act
            byte[] result = ChatCodec.WriteBundleResult(ChatStatus.Ok, new[] { device });

            // Assert
            Assert.Equal((byte)ChatStatus.Ok, result[0]);
            Assert.Equal(1, BinaryPrimitives.ReadUInt16BigEndian(result.AsSpan(1, 2)));
            Assert.Equal(3, result[3]);
            Assert.Equal("dev", Encoding.ASCII.GetString(result, 4, 3));
            Assert.Equal(7u, BinaryPrimitives.ReadUInt32BigEndian(result.AsSpan(39, 4)));
            Assert.Equal(8u, BinaryPrimitives.ReadUInt32BigEndian(result.AsSpan(43, 4)));
            Assert.Equal(1, result[143]);
            Assert.Equal(9u, BinaryPrimitives.ReadUInt32BigEndian(result.AsSpan(144, 4)));
            Assert.Equal(Fill(4, 32), result.AsSpan(148, 32).ToArray());
        }

        /// <summary>Proves a deliver frame starts with the message id, then the authenticated sender ids.</summary>
        [Fact]
        public void WriteDeliver_QueuedMessage_WritesSenderAndEnvelope()
        {
            // Arrange
            ChatQueuedMessage message = new ChatQueuedMessage(Fill(1, 16), "sender", "device", 42, Fill(2, 32), Fill(3, 32), new byte[] { 9, 9 });

            // Act
            byte[] frame = ChatCodec.WriteDeliver(message);

            // Assert
            Assert.Equal(Fill(1, 16), frame.AsSpan(0, 16).ToArray());
            Assert.Equal(6, frame[16]);
            Assert.Equal("sender", Encoding.ASCII.GetString(frame, 17, 6));
            Assert.Equal(42L, BinaryPrimitives.ReadInt64BigEndian(frame.AsSpan(17 + 6 + 1 + 6, 8)));
            Assert.Equal(new byte[] { 9, 9 }, frame.AsSpan(frame.Length - 2).ToArray());
        }

        /// <summary>Proves a report result writes the message id followed by the status byte.</summary>
        [Fact]
        public void WriteReportResult_IdAndStatus_WritesSeventeenBytes()
        {
            // Arrange
            byte[] id = Fill(5, 16);

            // Act
            byte[] result = ChatCodec.WriteMessageResult(id, ChatStatus.Ok);

            // Assert
            Assert.Equal(17, result.Length);
            Assert.Equal(id, result.AsSpan(0, 16).ToArray());
            Assert.Equal((byte)ChatStatus.Ok, result[16]);
        }

        private static byte[] BundlePayload(int prekeys)
        {
            List<byte> payload = new List<byte>();
            ChatCodec.WriteBytes(payload, Fill(1, 32));
            ChatCodec.WriteUInt32(payload, 7);
            ChatCodec.WriteUInt32(payload, 8);
            ChatCodec.WriteBytes(payload, Fill(2, 32));
            ChatCodec.WriteBytes(payload, Fill(3, 64));
            ChatCodec.WriteUInt16(payload, (ushort)prekeys);
            for (int index = 0; index < prekeys; index++)
            {
                ChatCodec.WriteUInt32(payload, (uint)(index + 1));
                ChatCodec.WriteBytes(payload, Fill((byte)(index + 20), 32));
            }

            return payload.ToArray();
        }
        private static byte[] Fill(byte value, int length)
        {
            byte[] bytes = new byte[length];
            for (int index = 0; index < length; index++)
            {
                bytes[index] = value;
            }

            return bytes;
        }

        private static byte[] ReportPayload()
        {
            List<byte> payload = new List<byte>();
            ChatCodec.WriteBytes(payload, Fill(6, 16));
            ChatCodec.WriteString(payload, "sender");
            ChatCodec.WriteString(payload, "device");
            ChatCodec.WriteInt64(payload, 1700000000000);
            ChatCodec.WriteBytes(payload, Fill(7, 32));
            ChatCodec.WriteBytes(payload, Fill(8, 32));
            ChatCodec.WriteBytes(payload, Fill(9, 32));
            ChatCodec.WriteBytes(payload, Encoding.ASCII.GetBytes("hello"));
            return payload.ToArray();
        }

        private static byte[] SendPayload(string[] recipients, byte[] envelope)
        {
            List<byte> payload = new List<byte>();
            ChatCodec.WriteBytes(payload, Fill(4, 16));
            ChatCodec.WriteBytes(payload, Fill(5, 32));
            payload.Add((byte)recipients.Length);
            foreach (string recipient in recipients)
            {
                ChatCodec.WriteString(payload, recipient);
            }

            ChatCodec.WriteBytes(payload, envelope);
            return payload.ToArray();
        }
    }
}
