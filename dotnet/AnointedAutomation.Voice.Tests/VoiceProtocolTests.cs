// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Coded by Takeria Thompson
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using AnointedAutomation.Voice;
using Xunit;

namespace AnointedAutomation.Voice.Tests
{

    public class VoiceProtocolTests
    {
        [Fact]
        public void AudioOut_RoundTrips()
        {
            byte[] clientPayload = new byte[] { 0, 0, 0, 9, 0xAA, 0xBB };
            byte[] frame = VoiceProtocol.BuildAudioOut(Encoding.ASCII.GetBytes("speaker"), clientPayload);
            Assert.Equal((byte)VoiceFrameType.AudioOut, frame[0]);
            int idLength;
            uint sequence;
            int opusOffset;
            Assert.True(VoiceProtocol.TryParseAudioOut(frame.AsSpan(VoiceProtocol.HeaderSize), out idLength, out sequence, out opusOffset));
            Assert.Equal(7, idLength);
            Assert.Equal(9u, sequence);
            Assert.Equal(0xAA, frame[VoiceProtocol.HeaderSize + opusOffset]);
        }

        [Theory]
        [InlineData(4, false)]
        [InlineData(5, true)]
        [InlineData(1279, true)]
        [InlineData(1280, false)]
        public void AudioPayloadLength_Limits(int length, bool expected)
        {
            Assert.Equal(expected, VoiceProtocol.IsValidAudioPayloadLength(length));
        }
        [Theory]
        [InlineData("party:42", true)]
        [InlineData("guild:ad-astra:7", true)]
        [InlineData("prox:server-1:scene.2", true)]
        [InlineData("anointed-room-slug", true)]
        [InlineData("user@example", true)]
        [InlineData("", false)]
        [InlineData("has space", false)]
        [InlineData("pipe|sep", false)]
        [InlineData("café", false)]
        public void IsValidId_FollowsTheRules(string id, bool expected)
        {
            Assert.Equal(expected, VoiceProtocol.IsValidId(id));
        }

        [Fact]
        public void IsValidId_RejectsNullAndTooLong()
        {
            Assert.False(VoiceProtocol.IsValidId(null));
            Assert.False(VoiceProtocol.IsValidId(new string('a', VoiceProtocol.MaxIdLength + 1)));
            Assert.True(VoiceProtocol.IsValidId(new string('a', VoiceProtocol.MaxIdLength)));
        }

        [Fact]
        public void ServerOnlyTypes_AreNotAllowedFromClients()
        {
            Assert.Equal(-1, VoiceProtocol.MaxClientPayload(VoiceFrameType.AudioOut));
            Assert.Equal(-1, VoiceProtocol.MaxClientPayload(VoiceFrameType.Unknown));
            Assert.Equal(VoiceProtocol.MaxAudioPayload, VoiceProtocol.MaxClientPayload(VoiceFrameType.Audio));
        }

        [Fact]
        public void TryParseAudioOut_RejectsShortPayload()
        {
            int idLength;
            uint sequence;
            int opusOffset;
            Assert.False(VoiceProtocol.TryParseAudioOut(new byte[] { 3, 1, 2, 3, 0, 0, 0, 1 }, out idLength, out sequence, out opusOffset));
            Assert.False(VoiceProtocol.TryParseAudioOut(new byte[0], out idLength, out sequence, out opusOffset));
        }
    }
}

