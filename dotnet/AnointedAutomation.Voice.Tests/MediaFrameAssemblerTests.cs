// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Buffers.Binary;
using System.Linq;
using System.Text;
using AnointedAutomation.Cryptography;
using AnointedAutomation.Voice;
using AnointedAutomation.Voice.Media;
using Xunit;

namespace AnointedAutomation.Voice.Tests
{
    /// <summary>Reassembling encrypted fragments into whole plain frames, including drops and the oldest-first cap.</summary>
    public sealed class MediaFrameAssemblerTests
    {
        private static readonly byte[] ChannelKey = Enumerable.Range(0, 32).Select(i => (byte)i).ToArray();

        private static byte[] EpochKey(uint epoch)
        {
            byte[] key = new byte[VoiceKeys.KeyLength];
            VoiceKeys.DeriveVoiceChannelKey(ChannelKey, "channel-1", epoch, key);
            return key;
        }

        private static byte[] Seal(MediaCipher cipher, byte track, byte flags, uint frameId, ushort fragmentIndex, ushort fragmentCount, ReadOnlySpan<byte> plain)
        {
            byte[] sealedFragment = new byte[MediaCipher.StreamIdSize + plain.Length + MediaCipher.TagSize];
            cipher.SealMediaFragment(track, flags, frameId, fragmentIndex, fragmentCount, plain, sealedFragment);
            return sealedFragment;
        }

        private static byte[] Payload(byte track, byte flags, uint frameId, ushort fragmentIndex, ushort fragmentCount, ReadOnlySpan<byte> sealedFragment)
        {
            byte[] payload = new byte[VoiceProtocol.MediaHeaderSize + sealedFragment.Length];
            payload[0] = track;
            payload[1] = flags;
            BinaryPrimitives.WriteUInt32BigEndian(payload.AsSpan(2, 4), frameId);
            BinaryPrimitives.WriteUInt16BigEndian(payload.AsSpan(6, 2), fragmentIndex);
            BinaryPrimitives.WriteUInt16BigEndian(payload.AsSpan(8, 2), fragmentCount);
            sealedFragment.CopyTo(payload.AsSpan(VoiceProtocol.MediaHeaderSize));
            return payload;
        }

        private static byte[] MediaOut(string sender, byte[] payload)
        {
            return VoiceProtocol.BuildMediaOut(Encoding.ASCII.GetBytes(sender), payload);
        }

        /// <summary>Proves three fragments delivered out of order reassemble into the identical 150,000 byte frame.</summary>
        [Fact]
        public void Add_ThreeFragmentsOutOfOrder_ReturnsTheWholeFrame()
        {
            // Arrange
            byte[] plain = new byte[150000];
            for (int i = 0; i < plain.Length; i++)
            {
                plain[i] = (byte)(i % 251);
            }

            using (MediaCipher cipher = new MediaCipher(EpochKey(1), "speaker", 42))
            using (MediaFrameAssembler assembler = new MediaFrameAssembler(EpochKey(1)))
            {
                byte[][] sealedFragments = new byte[3][];
                for (ushort i = 0; i < 3; i++)
                {
                    sealedFragments[i] = Seal(cipher, VoiceProtocol.MediaTrackCamera, VoiceProtocol.MediaFlagKeyFrame, 0, i, 3, plain.AsSpan(i * 50000, 50000));
                }

                // Act
                bool second = assembler.Add(MediaOut("speaker", Payload(VoiceProtocol.MediaTrackCamera, 1, 0, 2, 3, sealedFragments[2])).AsSpan(VoiceProtocol.HeaderSize), out byte[]? secondFrame, out string? _, out byte _0, out uint _1);
                bool first = assembler.Add(MediaOut("speaker", Payload(VoiceProtocol.MediaTrackCamera, 1, 0, 0, 3, sealedFragments[0])).AsSpan(VoiceProtocol.HeaderSize), out byte[]? firstFrame, out string? _, out byte _2, out uint _3);
                bool last = assembler.Add(MediaOut("speaker", Payload(VoiceProtocol.MediaTrackCamera, 1, 0, 1, 3, sealedFragments[1])).AsSpan(VoiceProtocol.HeaderSize), out byte[]? frame, out string? senderId, out byte track, out uint frameId);

                // Assert
                Assert.False(second);
                Assert.False(first);
                Assert.Null(secondFrame);
                Assert.Null(firstFrame);
                Assert.True(last);
                Assert.Equal(plain, frame);
                Assert.Equal("speaker", senderId);
                Assert.Equal(VoiceProtocol.MediaTrackCamera, track);
                Assert.Equal(0u, frameId);
                Assert.True(assembler.KeyFrame);
            }
        }

        /// <summary>
        /// Proves a frame missing one fragment is never delivered and is dropped once the next frame of the same sender
        /// and track completes.
        /// </summary>
        [Fact]
        public void Add_MissingFragment_IsDroppedWhenTheNextFrameCompletes()
        {
            // Arrange
            byte[] first = Enumerable.Range(0, 300).Select(i => (byte)i).ToArray();
            byte[] next = Enumerable.Range(0, 120).Select(i => (byte)(i + 1)).ToArray();

            using (MediaCipher cipher = new MediaCipher(EpochKey(1), "speaker", 7))
            using (MediaFrameAssembler assembler = new MediaFrameAssembler(EpochKey(1)))
            {
                byte[][] frag0 = new byte[3][];
                for (ushort i = 0; i < 3; i++)
                {
                    frag0[i] = Seal(cipher, VoiceProtocol.MediaTrackScreen, 0, 0, i, 3, first.AsSpan(i * 100, 100));
                }

                byte[] frag1 = Seal(cipher, VoiceProtocol.MediaTrackScreen, 0, 1, 0, 1, next);

                // Act
                bool partialA = assembler.Add(MediaOut("speaker", Payload(VoiceProtocol.MediaTrackScreen, 0, 0, 0, 3, frag0[0])).AsSpan(VoiceProtocol.HeaderSize), out byte[]? _, out string? _, out byte _0, out uint _1);
                bool partialB = assembler.Add(MediaOut("speaker", Payload(VoiceProtocol.MediaTrackScreen, 0, 0, 2, 3, frag0[2])).AsSpan(VoiceProtocol.HeaderSize), out byte[]? _, out string? _, out byte _2, out uint _3);
                bool completed = assembler.Add(MediaOut("speaker", Payload(VoiceProtocol.MediaTrackScreen, 0, 1, 0, 1, frag1)).AsSpan(VoiceProtocol.HeaderSize), out byte[]? frame, out string? _, out byte _4, out uint frameId);
                bool late = assembler.Add(MediaOut("speaker", Payload(VoiceProtocol.MediaTrackScreen, 0, 0, 1, 3, frag0[1])).AsSpan(VoiceProtocol.HeaderSize), out byte[]? lateFrame, out string? _, out byte _5, out uint _6);

                // Assert
                Assert.False(partialA);
                Assert.False(partialB);
                Assert.True(completed);
                Assert.Equal(next, frame);
                Assert.Equal(1u, frameId);
                Assert.False(late);
                Assert.Null(lateFrame);
            }
        }

        /// <summary>Proves at most four incomplete frames are kept per sender and track, dropping the oldest.</summary>
        [Fact]
        public void Add_FifthIncompleteFrame_DropsTheOldest()
        {
            // Arrange
            using (MediaCipher cipher = new MediaCipher(EpochKey(1), "speaker", 9))
            using (MediaFrameAssembler assembler = new MediaFrameAssembler(EpochKey(1)))
            {
                byte[][] firstFragments = new byte[5][];
                byte[][] secondFragments = new byte[5][];
                for (uint frameId = 0; frameId < 5; frameId++)
                {
                    firstFragments[frameId] = Seal(cipher, VoiceProtocol.MediaTrackCamera, 0, frameId, 0, 2, new byte[] { (byte)frameId });
                    secondFragments[frameId] = Seal(cipher, VoiceProtocol.MediaTrackCamera, 0, frameId, 1, 2, new byte[] { (byte)(frameId + 1) });
                }

                // Act
                for (uint frameId = 0; frameId < 5; frameId++)
                {
                    assembler.Add(MediaOut("speaker", Payload(VoiceProtocol.MediaTrackCamera, 0, frameId, 0, 2, firstFragments[frameId])).AsSpan(VoiceProtocol.HeaderSize), out byte[]? _, out string? _, out byte _0, out uint _1);
                }

                bool evicted = assembler.Add(MediaOut("speaker", Payload(VoiceProtocol.MediaTrackCamera, 0, 0, 1, 2, secondFragments[0])).AsSpan(VoiceProtocol.HeaderSize), out byte[]? evictedFrame, out string? _, out byte _2, out uint _3);
                bool newest = assembler.Add(MediaOut("speaker", Payload(VoiceProtocol.MediaTrackCamera, 0, 4, 1, 2, secondFragments[4])).AsSpan(VoiceProtocol.HeaderSize), out byte[]? frame, out string? _, out byte _4, out uint frameId4);

                // Assert
                Assert.False(evicted);
                Assert.Null(evictedFrame);
                Assert.True(newest);
                Assert.Equal(new byte[] { 4, 5 }, frame);
                Assert.Equal(4u, frameId4);
            }
        }

        /// <summary>
        /// Proves a later fragment that disagrees with the frame's fragment count is rejected without throwing, even when
        /// its index is beyond the slots the first fragment sized.
        /// </summary>
        [Fact]
        public void Add_FragmentWithAnotherCount_IsRejectedWithoutThrowing()
        {
            // Arrange
            using (MediaCipher cipher = new MediaCipher(EpochKey(1), "speaker", 13))
            using (MediaFrameAssembler assembler = new MediaFrameAssembler(EpochKey(1)))
            {
                byte[] first = Seal(cipher, VoiceProtocol.MediaTrackCamera, 0, 0, 0, 2, new byte[] { 1 });
                byte[] disagreeing = Seal(cipher, VoiceProtocol.MediaTrackCamera, 0, 0, 3, 4, new byte[] { 4 });
                bool partial = assembler.Add(MediaOut("speaker", Payload(VoiceProtocol.MediaTrackCamera, 0, 0, 0, 2, first)).AsSpan(VoiceProtocol.HeaderSize), out byte[]? _, out string? _, out byte _0, out uint _1);

                // Act
                bool added = assembler.Add(MediaOut("speaker", Payload(VoiceProtocol.MediaTrackCamera, 0, 0, 3, 4, disagreeing)).AsSpan(VoiceProtocol.HeaderSize), out byte[]? frame, out string? _, out byte _2, out uint _3);

                // Assert
                Assert.False(partial);
                Assert.False(added);
                Assert.Null(frame);
            }
        }

        /// <summary>Proves a tampered fragment is rejected and its frame is never delivered.</summary>
        [Fact]
        public void Add_TamperedFragment_IsRejected()
        {
            // Arrange
            using (MediaCipher cipher = new MediaCipher(EpochKey(1), "speaker", 11))
            using (MediaFrameAssembler assembler = new MediaFrameAssembler(EpochKey(1)))
            {
                byte[] sealedFragment = Seal(cipher, VoiceProtocol.MediaTrackCamera, 0, 0, 0, 1, new byte[] { 1, 2, 3 });
                sealedFragment[sealedFragment.Length - 1] ^= 0x01;

                // Act
                bool added = assembler.Add(MediaOut("speaker", Payload(VoiceProtocol.MediaTrackCamera, 0, 0, 0, 1, sealedFragment)).AsSpan(VoiceProtocol.HeaderSize), out byte[]? frame, out string? _, out byte _0, out uint _1);

                // Assert
                Assert.False(added);
                Assert.Null(frame);
            }
        }
    }
}
