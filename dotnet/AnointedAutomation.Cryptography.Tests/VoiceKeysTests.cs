// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Text.Json;
using AnointedAutomation.Cryptography;
using Xunit;

namespace AnointedAutomation.Cryptography.Tests
{
    /// <summary>Proves the voice channel key derivation: epoch binding, channel binding and the committed vector.</summary>
    public class VoiceKeysTests
    {
        private static readonly byte[] ChannelKey = Fill(0x30, 32);

        private static byte[] Fill(byte value, int length)
        {
            byte[] bytes = new byte[length];
            for (int index = 0; index < length; index++)
            {
                bytes[index] = value;
            }

            return bytes;
        }

        /// <summary>Proves epoch 0 is refused and a key that is not 32 bytes is refused.</summary>
        [Fact]
        public void DeriveVoiceChannelKey_InvalidInputs_Throw()
        {
            // Arrange
            byte[] output = new byte[32];

            // Act / Assert
            Assert.Throws<ArgumentOutOfRangeException>(() => VoiceKeys.DeriveVoiceChannelKey(ChannelKey, "channel", 0, output));
            Assert.Throws<ArgumentException>(() => VoiceKeys.DeriveVoiceChannelKey(ChannelKey.AsSpan(0, 31), "channel", 1, output));
            Assert.Throws<ArgumentException>(() => VoiceKeys.DeriveVoiceChannelKey(ChannelKey, "channel", 1, new byte[31]));
        }

        /// <summary>Proves epoch 1 and epoch 2 derive different keys and the output is 32 bytes.</summary>
        [Fact]
        public void DeriveVoiceChannelKey_DifferentEpochs_Differ()
        {
            // Arrange
            byte[] first = new byte[32];
            byte[] second = new byte[32];

            // Act
            VoiceKeys.DeriveVoiceChannelKey(ChannelKey, "channel", 1, first);
            VoiceKeys.DeriveVoiceChannelKey(ChannelKey, "channel", 2, second);

            // Assert
            Assert.Equal(32, first.Length);
            Assert.NotEqual(first, second);
        }

        /// <summary>Proves different channel ids derive different keys, with no case folding.</summary>
        [Fact]
        public void DeriveVoiceChannelKey_DifferentChannelIds_Differ()
        {
            // Arrange
            byte[] lower = new byte[32];
            byte[] upper = new byte[32];

            // Act
            VoiceKeys.DeriveVoiceChannelKey(ChannelKey, "channel", 1, lower);
            VoiceKeys.DeriveVoiceChannelKey(ChannelKey, "CHANNEL", 1, upper);

            // Assert
            Assert.NotEqual(lower, upper);
        }

        /// <summary>Proves the committed vector in <c>Own/voice-key.json</c> reproduces the derived key byte for byte.</summary>
        [Fact]
        public void DeriveVoiceChannelKey_OwnVector_MatchesExpectedBytes()
        {
            // Arrange
            OwnVectors.WriteAll();
            using JsonDocument document = TestVectors.Load("Own", "voice-key.json");
            JsonElement root = document.RootElement;
            byte[] channelKey = TestVectors.FromHex(root.GetProperty("channelKey").GetString()!);
            string channelId = root.GetProperty("channelId").GetString()!;
            uint epoch = (uint)root.GetProperty("epoch").GetInt64();
            byte[] expected = TestVectors.FromHex(root.GetProperty("key").GetString()!);

            // Act
            byte[] actual = new byte[VoiceKeys.KeyLength];
            VoiceKeys.DeriveVoiceChannelKey(channelKey, channelId, epoch, actual);

            // Assert
            Assert.Equal(expected, actual);
        }
    }
}
