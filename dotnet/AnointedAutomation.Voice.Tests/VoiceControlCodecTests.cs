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

    public class VoiceControlCodecTests
    {
        [Fact]
        public void ChangeAllowed_RoundTrips()
        {
            VoiceControlCommand command = VoiceControlCommand.ChangeAllowed("prox:s1:scene", "listener", new[] { "a", "b" }, new[] { "c" });
            VoiceControlCommand? decoded;
            Assert.True(VoiceControlCodec.TryDecode(VoiceControlCodec.Encode(command), out decoded));
            Assert.Equal(VoiceControlOp.ChangeAllowed, decoded.Op);
            Assert.Equal("prox:s1:scene", decoded.RoomId);
            Assert.Equal("listener", decoded.UserId);
            Assert.Equal(2, decoded.Add.Count);
            Assert.Equal("a", decoded.Add[0]);
            Assert.Equal("b", decoded.Add[1]);
            Assert.Equal("c", Assert.Single(decoded.Remove));
        }

        [Fact]
        public void Encode_RejectsInvalidIds()
        {
            Assert.Throws<ArgumentException>(() => VoiceControlCodec.Encode(VoiceControlCommand.Mute("room", "bad id")));
        }

        [Fact]
        public void Invalidate_AndCloseRoom_RoundTrip()
        {
            VoiceControlCommand? decoded;
            Assert.True(VoiceControlCodec.TryDecode(VoiceControlCodec.Encode(VoiceControlCommand.Invalidate("u")), out decoded));
            Assert.Equal(VoiceControlOp.Invalidate, decoded.Op);
            Assert.True(VoiceControlCodec.TryDecode(VoiceControlCodec.Encode(VoiceControlCommand.CloseRoom("room-slug")), out decoded));
            Assert.Equal("room-slug", decoded.RoomId);
        }

        [Fact]
        public void TryDecode_AcceptsMinimalMute()
        {
            VoiceControlCommand? decoded;
            Assert.True(VoiceControlCodec.TryDecode(new byte[] { 3, 1, (byte)'r', 1, (byte)'u', 0, 0, 0, 0 }, out decoded));
            Assert.Equal(VoiceControlOp.Mute, decoded.Op);
        }

        [Theory]
        [InlineData(new byte[0])]
        [InlineData(new byte[] { 0 })]
        [InlineData(new byte[] { 99, 0, 0, 0, 0, 0, 0 })]
        [InlineData(new byte[] { 3, 1, (byte)'r', 1, (byte)'u', 0, 0 })]
        [InlineData(new byte[] { 3, 1, (byte)'r', 1, (byte)'u', 0, 1, 1, (byte)'x', 0, 0 })]
        [InlineData(new byte[] { 3, 1, (byte)'r', 1, (byte)'u', 0, 0, 0, 0, 7 })]
        [InlineData(new byte[] { 3, 9, (byte)'r' })]
        public void TryDecode_RejectsMalformed(byte[] payload)
        {
            VoiceControlCommand? decoded;
            Assert.False(VoiceControlCodec.TryDecode(payload, out decoded));
            Assert.Null(decoded);
        }
    }
}

