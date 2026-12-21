// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Linq;
using AnointedAutomation.Cryptography;
using AnointedAutomation.Voice.Media;
using Xunit;

namespace AnointedAutomation.Voice.Tests
{
    /// <summary>Sealing and opening audio and media fragments, nonce uniqueness and the epoch separation.</summary>
    public sealed class MediaCipherTests
    {
        private static readonly byte[] ChannelKey = Enumerable.Range(0, 32).Select(i => (byte)i).ToArray();

        /// <summary>Proves a cipher built from another channel key cannot open the sender's audio.</summary>
        [Fact]
        public void AnotherChannelCipher_CannotOpenTheStream()
        {
            // Arrange
            byte[] otherChannel = new byte[VoiceKeys.KeyLength];
            VoiceKeys.DeriveVoiceChannelKey(ChannelKey, "channel-2", 1, otherChannel);
            using (MediaCipher sender = Cipher(1, 7, "sender"))
            using (MediaCipher other = new MediaCipher(otherChannel, "receiver", 7))
            {
                byte[] opus = new byte[] { 4, 5 };
                byte[] sealedBytes = new byte[MediaCipher.StreamIdSize + opus.Length + MediaCipher.TagSize];
                sender.SealAudio(opus, 0, sealedBytes);

                // Act
                bool ok = other.TryOpenAudio(sealedBytes, 0, "sender", new byte[opus.Length], out int length);

                // Assert
                Assert.False(ok);
                Assert.Equal(0, length);
            }
        }

        /// <summary>Proves two ciphers with different stream ids never build the same nonce for one sequence.</summary>
        [Fact]
        public void BuildAudioNonce_DifferentStreamIds_NeverMatch()
        {
            // Arrange
            using (MediaCipher first = Cipher(1, 1, "sender"))
            using (MediaCipher second = Cipher(1, 2, "sender"))
            {
                byte[] firstNonce = new byte[MediaCipher.NonceSize];
                byte[] secondNonce = new byte[MediaCipher.NonceSize];

                // Act
                first.BuildAudioNonce(9, firstNonce);
                second.BuildAudioNonce(9, secondNonce);

                // Assert
                Assert.NotEqual(Convert.ToHexString(firstNonce), Convert.ToHexString(secondNonce));
            }
        }

        /// <summary>Proves 100,000 increasing sequences on one cipher produce 100,000 distinct nonces.</summary>
        [Fact]
        public void BuildAudioNonce_IncreasingSequences_AreAllDistinct()
        {
            // Arrange
            using (MediaCipher cipher = Cipher(1, 7, "sender"))
            {
                HashSet<string> nonces = new HashSet<string>(StringComparer.Ordinal);
                byte[] nonce = new byte[MediaCipher.NonceSize];

                // Act
                for (uint sequence = 0; sequence < 100000; sequence++)
                {
                    cipher.BuildAudioNonce(sequence, nonce);
                    nonces.Add(Convert.ToHexString(nonce));
                }

                // Assert
                Assert.Equal(100000, nonces.Count);
            }
        }

        /// <summary>Proves a cipher for epoch 2 cannot open ciphertext sealed with the epoch 1 voice channel key.</summary>
        [Fact]
        public void EpochTwoCipher_CannotOpenEpochOneCiphertext()
        {
            // Arrange
            using (MediaCipher epochOne = Cipher(1, 7, "sender"))
            using (MediaCipher epochTwo = Cipher(2, 7, "sender"))
            {
                byte[] opus = new byte[] { 9, 8, 7 };
                byte[] sealedBytes = new byte[MediaCipher.StreamIdSize + opus.Length + MediaCipher.TagSize];
                epochOne.SealAudio(opus, 0, sealedBytes);

                // Act
                bool ok = epochTwo.TryOpenAudio(sealedBytes, 0, "sender", new byte[opus.Length], out int length);

                // Assert
                Assert.False(ok);
                Assert.Equal(0, length);
            }
        }

        /// <summary>Proves a receiver holding only the voice channel key can open another sender's stream.</summary>
        [Fact]
        public void ReceiverCipher_CanOpenAnotherSendersStream()
        {
            // Arrange
            using (MediaCipher sender = Cipher(1, 7, "sender"))
            using (MediaCipher receiver = Cipher(1, 7, "receiver"))
            {
                byte[] opus = new byte[] { 4, 5 };
                byte[] sealedBytes = new byte[MediaCipher.StreamIdSize + opus.Length + MediaCipher.TagSize];
                sender.SealAudio(opus, 0, sealedBytes);
                byte[] opened = new byte[opus.Length];

                // Act
                bool ok = receiver.TryOpenAudio(sealedBytes, 0, "sender", opened, out int length);

                // Assert
                Assert.True(ok);
                Assert.Equal(opus.Length, length);
                Assert.Equal(opus, opened);
            }
        }

        /// <summary>Proves a 1256 byte Opus packet is rejected before any output is written.</summary>
        [Fact]
        public void SealAudio_1256Bytes_Throws()
        {
            // Arrange
            using (MediaCipher cipher = Cipher(1, 7, "sender"))
            {
                byte[] opus = new byte[MediaCipher.MaxOpusPacketBytes + 1];
                byte[] sealedBytes = new byte[MediaCipher.StreamIdSize + opus.Length + MediaCipher.TagSize];

                // Act
                Action seal = () => cipher.SealAudio(opus, 0, sealedBytes);

                // Assert
                Assert.Throws<ArgumentOutOfRangeException>(seal);
            }
        }

        /// <summary>Proves flipping any one bit of a sealed audio payload makes it fail authentication.</summary>
        [Fact]
        public void SealAudio_FlippingAnyBit_FailsToOpen()
        {
            // Arrange
            using (MediaCipher cipher = Cipher(1, 7, "sender"))
            {
                byte[] opus = new byte[] { 0x10, 0x20, 0x30, 0x40 };
                byte[] sealedBytes = new byte[MediaCipher.StreamIdSize + opus.Length + MediaCipher.TagSize];
                cipher.SealAudio(opus, 3, sealedBytes);
                byte[] opened = new byte[opus.Length];

                // Act
                int accepted = 0;
                for (int i = 0; i < sealedBytes.Length; i++)
                {
                    for (int bit = 0; bit < 8; bit++)
                    {
                        byte[] tampered = (byte[])sealedBytes.Clone();
                        tampered[i] ^= (byte)(1 << bit);
                        if (cipher.TryOpenAudio(tampered, 3, "sender", opened, out int _))
                        {
                            accepted++;
                        }
                    }
                }

                // Assert
                Assert.Equal(0, accepted);
            }
        }

        /// <summary>Proves the last sequence value is refused so the caller starts a new epoch instead of reusing a nonce.</summary>
        [Fact]
        public void SealAudio_MaxValueSequence_Throws()
        {
            // Arrange
            using (MediaCipher cipher = Cipher(1, 7, "sender"))
            {
                byte[] opus = new byte[] { 1 };
                byte[] sealedBytes = new byte[MediaCipher.StreamIdSize + opus.Length + MediaCipher.TagSize];

                // Act
                Action seal = () => cipher.SealAudio(opus, uint.MaxValue, sealedBytes);

                // Assert
                Assert.Throws<InvalidOperationException>(seal);
            }
        }

        /// <summary>Proves a repeated sequence number is refused, so a nonce can never repeat on one stream.</summary>
        [Fact]
        public void SealAudio_RepeatedSequence_Throws()
        {
            // Arrange
            using (MediaCipher cipher = Cipher(1, 7, "sender"))
            {
                byte[] opus = new byte[] { 1 };
                byte[] sealedBytes = new byte[MediaCipher.StreamIdSize + opus.Length + MediaCipher.TagSize];
                cipher.SealAudio(opus, 4, sealedBytes);

                // Act
                Action seal = () => cipher.SealAudio(opus, 4, sealedBytes);

                // Assert
                Assert.Throws<InvalidOperationException>(seal);
            }
        }

        /// <summary>Proves a one byte and the largest allowed Opus packet open back to the identical bytes.</summary>
        [Theory]
        [InlineData(1)]
        [InlineData(MediaCipher.MaxOpusPacketBytes)]
        public void SealAudio_ThenOpen_ReturnsTheSamePacket(int length)
        {
            // Arrange
            using (MediaCipher cipher = Cipher(1, 7, "sender"))
            {
                byte[] opus = Enumerable.Range(0, length).Select(i => (byte)i).ToArray();
                byte[] sealedBytes = new byte[MediaCipher.StreamIdSize + opus.Length + MediaCipher.TagSize];
                byte[] opened = new byte[opus.Length];

                // Act
                cipher.SealAudio(opus, 0, sealedBytes);
                bool ok = cipher.TryOpenAudio(sealedBytes, 0, "sender", opened, out int openedLength);

                // Assert
                Assert.True(ok);
                Assert.Equal(opus.Length, openedLength);
                Assert.Equal(opus, opened);
            }
        }

        /// <summary>Proves a media fragment round trips through seal and open.</summary>
        [Fact]
        public void SealMediaFragment_ThenOpen_ReturnsTheSameFragment()
        {
            // Arrange
            using (MediaCipher cipher = Cipher(1, 7, "sender"))
            {
                byte[] plain = new byte[3000];
                plain[0] = 0xAB;
                plain[2999] = 0xCD;
                byte[] sealedFragment = new byte[MediaCipher.StreamIdSize + plain.Length + MediaCipher.TagSize];
                byte[] opened = new byte[plain.Length];

                // Act
                cipher.SealMediaFragment(VoiceProtocol.MediaTrackScreen, VoiceProtocol.MediaFlagKeyFrame, 4, 1, 2, plain, sealedFragment);
                bool ok = cipher.TryOpenMediaFragment(sealedFragment, "sender", new MediaFragmentHeader(VoiceProtocol.MediaTrackScreen, VoiceProtocol.MediaFlagKeyFrame, 4, 1, 2), opened, out int length);

                // Assert
                Assert.True(ok);
                Assert.Equal(plain.Length, length);
                Assert.Equal(plain, opened);
            }
        }

        /// <summary>Proves a payload cannot be opened as another sender.</summary>
        [Fact]
        public void TryOpenAudio_AnotherSender_ReturnsFalse()
        {
            // Arrange
            using (MediaCipher cipher = Cipher(1, 7, "sender"))
            {
                byte[] opus = new byte[] { 1, 2, 3 };
                byte[] sealedBytes = new byte[MediaCipher.StreamIdSize + opus.Length + MediaCipher.TagSize];
                cipher.SealAudio(opus, 0, sealedBytes);

                // Act
                bool ok = cipher.TryOpenAudio(sealedBytes, 0, "other-sender", new byte[opus.Length], out int length);

                // Assert
                Assert.False(ok);
                Assert.Equal(0, length);
            }
        }

        /// <summary>Proves a payload cannot be opened under a different sequence number.</summary>
        [Fact]
        public void TryOpenAudio_AnotherSequence_ReturnsFalse()
        {
            // Arrange
            using (MediaCipher cipher = Cipher(1, 7, "sender"))
            {
                byte[] opus = new byte[] { 1, 2, 3 };
                byte[] sealedBytes = new byte[MediaCipher.StreamIdSize + opus.Length + MediaCipher.TagSize];
                cipher.SealAudio(opus, 5, sealedBytes);

                // Act
                bool ok = cipher.TryOpenAudio(sealedBytes, 6, "sender", new byte[opus.Length], out int length);

                // Assert
                Assert.False(ok);
                Assert.Equal(0, length);
            }
        }

        /// <summary>Proves a media fragment does not open under another track, flag, frame id or index.</summary>
        [Fact]
        public void TryOpenMediaFragment_WrongHeader_ReturnsFalse()
        {
            // Arrange
            using (MediaCipher cipher = Cipher(1, 7, "sender"))
            {
                byte[] plain = new byte[] { 1, 2, 3 };
                byte[] sealedFragment = new byte[MediaCipher.StreamIdSize + plain.Length + MediaCipher.TagSize];
                cipher.SealMediaFragment(VoiceProtocol.MediaTrackCamera, 0, 4, 0, 1, plain, sealedFragment);
                byte[] opened = new byte[plain.Length];

                // Act
                bool wrongTrack = cipher.TryOpenMediaFragment(sealedFragment, "sender", new MediaFragmentHeader(VoiceProtocol.MediaTrackScreen, 0, 4, 0, 1), opened, out int _);
                bool wrongFlag = cipher.TryOpenMediaFragment(sealedFragment, "sender", new MediaFragmentHeader(VoiceProtocol.MediaTrackCamera, VoiceProtocol.MediaFlagKeyFrame, 4, 0, 1), opened, out int _);
                bool wrongFrame = cipher.TryOpenMediaFragment(sealedFragment, "sender", new MediaFragmentHeader(VoiceProtocol.MediaTrackCamera, 0, 5, 0, 1), opened, out int _);
                bool wrongIndex = cipher.TryOpenMediaFragment(sealedFragment, "sender", new MediaFragmentHeader(VoiceProtocol.MediaTrackCamera, 0, 4, 1, 2), opened, out int _);

                // Assert
                Assert.False(wrongTrack);
                Assert.False(wrongFlag);
                Assert.False(wrongFrame);
                Assert.False(wrongIndex);
            }
        }

        private static MediaCipher Cipher(uint epoch, uint streamId, string sender)
        {
            return new MediaCipher(EpochKey(epoch), sender, streamId);
        }

        private static byte[] EpochKey(uint epoch)
        {
            byte[] key = new byte[VoiceKeys.KeyLength];
            VoiceKeys.DeriveVoiceChannelKey(ChannelKey, "channel-1", epoch, key);
            return key;
        }
    }
}
