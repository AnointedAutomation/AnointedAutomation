// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Buffers.Binary;
using System.Text;
using AnointedAutomation.Voice;
using Xunit;

namespace AnointedAutomation.Voice.Tests
{
    /// <summary>Validation of the fragment layout of a client Media payload.</summary>
    public sealed class MediaProtocolTests
    {
        private static byte[] Payload(byte track, byte flags, uint frameId, ushort fragmentIndex, ushort fragmentCount, int fragmentLength)
        {
            byte[] payload = new byte[VoiceProtocol.MediaHeaderSize + fragmentLength];
            payload[0] = track;
            payload[1] = flags;
            BinaryPrimitives.WriteUInt32BigEndian(payload.AsSpan(2, 4), frameId);
            BinaryPrimitives.WriteUInt16BigEndian(payload.AsSpan(6, 2), fragmentIndex);
            BinaryPrimitives.WriteUInt16BigEndian(payload.AsSpan(8, 2), fragmentCount);
            return payload;
        }

        /// <summary>Proves a 9 byte payload is too short to hold a header.</summary>
        [Fact]
        public void IsValidMediaPayload_LengthNine_IsFalse()
        {
            // Arrange
            byte[] payload = new byte[9];

            // Act
            bool valid = VoiceProtocol.IsValidMediaPayload(payload);

            // Assert
            Assert.False(valid);
        }

        /// <summary>Proves a header with no fragment byte is rejected.</summary>
        [Fact]
        public void IsValidMediaPayload_LengthTenWithNoFragment_IsFalse()
        {
            // Arrange
            byte[] payload = Payload(1, 0, 0, 0, 1, 0);

            // Act
            bool valid = VoiceProtocol.IsValidMediaPayload(payload);

            // Assert
            Assert.False(valid);
        }

        /// <summary>Proves a fragment count of zero is rejected.</summary>
        [Fact]
        public void IsValidMediaPayload_FragmentCountZero_IsFalse()
        {
            // Arrange
            byte[] payload = Payload(1, 0, 0, 0, 0, 1);

            // Act
            bool valid = VoiceProtocol.IsValidMediaPayload(payload);

            // Assert
            Assert.False(valid);
        }

        /// <summary>Proves a fragment count above 64 is rejected.</summary>
        [Fact]
        public void IsValidMediaPayload_FragmentCountSixtyFive_IsFalse()
        {
            // Arrange
            byte[] payload = Payload(1, 0, 0, 0, 65, 1);

            // Act
            bool valid = VoiceProtocol.IsValidMediaPayload(payload);

            // Assert
            Assert.False(valid);
        }

        /// <summary>Proves a fragment index equal to the fragment count is rejected.</summary>
        [Fact]
        public void IsValidMediaPayload_FragmentIndexEqualsCount_IsFalse()
        {
            // Arrange
            byte[] payload = Payload(1, 0, 0, 3, 3, 1);

            // Act
            bool valid = VoiceProtocol.IsValidMediaPayload(payload);

            // Assert
            Assert.False(valid);
        }

        /// <summary>Proves an unknown track value of zero is rejected.</summary>
        [Fact]
        public void IsValidMediaPayload_TrackZero_IsFalse()
        {
            // Arrange
            byte[] payload = Payload(0, 0, 0, 0, 1, 1);

            // Act
            bool valid = VoiceProtocol.IsValidMediaPayload(payload);

            // Assert
            Assert.False(valid);
        }

        /// <summary>Proves an unknown track value of three is rejected.</summary>
        [Fact]
        public void IsValidMediaPayload_TrackThree_IsFalse()
        {
            // Arrange
            byte[] payload = Payload(3, 0, 0, 0, 1, 1);

            // Act
            bool valid = VoiceProtocol.IsValidMediaPayload(payload);

            // Assert
            Assert.False(valid);
        }

        /// <summary>Proves a flags bit other than the key-frame bit is rejected.</summary>
        [Fact]
        public void IsValidMediaPayload_FlagsTwo_IsFalse()
        {
            // Arrange
            byte[] payload = Payload(1, 0x02, 0, 0, 1, 1);

            // Act
            bool valid = VoiceProtocol.IsValidMediaPayload(payload);

            // Assert
            Assert.False(valid);
        }

        /// <summary>Proves a fragment larger than 60000 bytes is rejected.</summary>
        [Fact]
        public void IsValidMediaPayload_FragmentOfSixtyThousandAndOne_IsFalse()
        {
            // Arrange
            byte[] payload = Payload(1, 0, 0, 0, 1, VoiceProtocol.MaxMediaFragmentBytes + 1);

            // Act
            bool valid = VoiceProtocol.IsValidMediaPayload(payload);

            // Assert
            Assert.False(valid);
        }

        /// <summary>Proves the largest camera fragment with no flags is accepted.</summary>
        [Fact]
        public void IsValidMediaPayload_LargestCameraFragment_IsTrue()
        {
            // Arrange
            byte[] payload = Payload(1, 0, 0, 0, 1, VoiceProtocol.MaxMediaFragmentBytes);

            // Act
            bool valid = VoiceProtocol.IsValidMediaPayload(payload);

            // Assert
            Assert.True(valid);
        }

        /// <summary>Proves a screen-share key frame is accepted.</summary>
        [Fact]
        public void IsValidMediaPayload_ScreenKeyFrame_IsTrue()
        {
            // Arrange
            byte[] payload = Payload(2, 1, 7, 0, 2, 100);

            // Act
            bool valid = VoiceProtocol.IsValidMediaPayload(payload);

            // Assert
            Assert.True(valid);
        }

        /// <summary>Proves the server stamps the token sender id and keeps the client payload byte for byte.</summary>
        [Fact]
        public void BuildMediaOut_StampsSenderAndCopiesThePayload()
        {
            // Arrange
            byte[] sender = Encoding.ASCII.GetBytes("speaker");
            byte[] payload = Payload(1, 1, 9, 1, 2, 5);

            // Act
            byte[] frame = VoiceProtocol.BuildMediaOut(sender, payload);

            // Assert
            Assert.Equal((byte)VoiceFrameType.MediaOut, frame[0]);
            int length = (frame[1] << 8) | frame[2];
            Assert.Equal(1 + sender.Length + payload.Length, length);
            Assert.Equal(sender.Length, frame[VoiceProtocol.HeaderSize]);
            Assert.Equal("speaker", Encoding.ASCII.GetString(frame, VoiceProtocol.HeaderSize + 1, sender.Length));
            Assert.True(VoiceProtocol.TryParseMediaOut(frame.AsSpan(VoiceProtocol.HeaderSize, length), out int idLength, out int clientOffset));
            Assert.Equal(sender.Length, idLength);
            Assert.Equal(payload, frame.AsSpan(VoiceProtocol.HeaderSize + clientOffset, length - clientOffset).ToArray());
        }
    }
}
