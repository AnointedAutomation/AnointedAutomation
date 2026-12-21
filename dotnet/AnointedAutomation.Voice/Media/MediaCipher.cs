// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Buffers.Binary;
using System.Security.Cryptography;
using System.Text;
using AnointedAutomation.Cryptography;

namespace AnointedAutomation.Voice.Media
{
    /// <summary>
    /// Seals and opens the end-to-end media of one stream: audio packets and video or screen-share fragments, with
    /// AES-256-GCM under a key derived from the voice channel key and the sender's user id. The relay only ever sees
    /// ciphertext. A cipher is bound to one <c>streamId</c>; a sender creates a new cipher (and a new stream id) on every
    /// connection and every epoch change. Nonces never repeat for one stream: the sequence and frame id must increase, and
    /// reaching <see cref="uint.MaxValue"/> throws so the caller starts a new epoch.
    /// </summary>
    public sealed class MediaCipher : IDisposable
    {
        internal const int KeySize = 32;

        /// <summary>Largest Opus packet the audio API accepts (the relay's 1275 byte payload minus the stream id and tag).</summary>
        public const int MaxOpusPacketBytes = 1255;

        /// <summary>Largest plain media fragment the fragment API accepts (60000 minus the stream id and tag).</summary>
        public const int MaxPlainFragmentBytes = 59980;
        internal const int NonceSize = 12;

        /// <summary>Bytes of the stream id that prefixes every sealed value and every nonce.</summary>
        public const int StreamIdSize = 4;

        /// <summary>Bytes of the GCM authentication tag.</summary>
        public const int TagSize = 16;

        private static readonly byte[] SenderLabel = Encoding.ASCII.GetBytes("AnointedAutomation.Voice.Media.Sender");
        private readonly uint _streamId;

        private readonly byte[] _channelKey;
        private readonly int[] _lastFragmentIndexes = new int[3] { -1, -1, -1 };
        private readonly long[] _lastFrameIds = new long[3] { -1, -1, -1 };
        private readonly byte[] _senderKey;
        private readonly string _senderUserId;
        private bool _disposed;
        private long _lastSequence = -1;

        /// <summary>
        /// Derives the sender key for <paramref name="senderUserId"/> from the voice channel key and a random stream id.
        /// </summary>
        /// <param name="voiceChannelKey32">The 32 byte voice channel key of the current epoch.</param>
        /// <param name="senderUserId">The sender's user id (a valid voice id).</param>
        /// <param name="streamId">A random stream id from <see cref="NewStreamId"/>.</param>
        /// <exception cref="ArgumentException">The key is not 32 bytes or the user id is not a valid voice id.</exception>
        public MediaCipher(ReadOnlySpan<byte> voiceChannelKey32, string senderUserId, uint streamId)
        {
            if (voiceChannelKey32.Length != KeySize)
            {
                throw new ArgumentException("A voice channel key must be 32 bytes.", nameof(voiceChannelKey32));
            }

            if (!VoiceProtocol.IsValidId(senderUserId))
            {
                throw new ArgumentException("A sender user id must be a valid voice id.", nameof(senderUserId));
            }

            _senderUserId = senderUserId;
            _streamId = streamId;
            _channelKey = GC.AllocateUninitializedArray<byte>(KeySize, pinned: true);
            _senderKey = GC.AllocateUninitializedArray<byte>(KeySize, pinned: true);
            voiceChannelKey32.CopyTo(_channelKey);
            DeriveSenderKey(_channelKey, senderUserId, _senderKey);
        }

        /// <summary>The stream id this cipher seals under.</summary>
        internal uint StreamId
        {
            get { return _streamId; }
        }

        /// <summary>Zeroes the key material. The cipher cannot be used afterwards.</summary>
        public void Dispose()
        {
            if (_disposed)
            {
                return;
            }

            _disposed = true;
            CryptographicOperations.ZeroMemory(_channelKey);
            CryptographicOperations.ZeroMemory(_senderKey);
        }

        /// <summary>A fresh random stream id, one per connection and per epoch change.</summary>
        /// <returns>The 4 random bytes as an unsigned big-endian value.</returns>
        public static uint NewStreamId()
        {
            Span<byte> bytes = stackalloc byte[StreamIdSize];
            RandomNumberGenerator.Fill(bytes);
            return BinaryPrimitives.ReadUInt32BigEndian(bytes);
        }

        /// <summary>
        /// Seals one Opus packet into <c>[streamId u32][ciphertext][tag 16]</c>. The caller puts the 4 byte sequence in
        /// front, so the relay sees <c>[sequence][streamId][ciphertext][tag]</c>.
        /// </summary>
        /// <param name="opusPacket">The Opus packet, 1 to 1255 bytes.</param>
        /// <param name="sequence">The packet's sequence number; it must increase and never reach <see cref="uint.MaxValue"/>.</param>
        /// <param name="output">The destination, exactly 4 plus the packet length plus 16 bytes.</param>
        /// <returns>The number of bytes written.</returns>
        /// <exception cref="ArgumentOutOfRangeException">The packet is empty or longer than 1255 bytes.</exception>
        /// <exception cref="ArgumentException">The destination has the wrong length.</exception>
        /// <exception cref="InvalidOperationException">The sequence repeats or reached <see cref="uint.MaxValue"/>; start a new epoch.</exception>
        public int SealAudio(ReadOnlySpan<byte> opusPacket, uint sequence, Span<byte> output)
        {
            ObjectDisposedException.ThrowIf(_disposed, this);
            if (opusPacket.Length < 1 || opusPacket.Length > MaxOpusPacketBytes)
            {
                throw new ArgumentOutOfRangeException(nameof(opusPacket), "An Opus packet must be 1 to 1255 bytes.");
            }

            if (output.Length != StreamIdSize + opusPacket.Length + TagSize)
            {
                throw new ArgumentException("The destination must be the stream id, the ciphertext and the 16 byte tag.", nameof(output));
            }

            CheckAudioSequence(sequence);
            Span<byte> nonce = stackalloc byte[NonceSize];
            BuildAudioNonce(sequence, nonce);
            Span<byte> aad = stackalloc byte[5];
            BinaryPrimitives.WriteUInt32BigEndian(aad, sequence);
            aad[4] = 0;
            BinaryPrimitives.WriteUInt32BigEndian(output.Slice(0, StreamIdSize), _streamId);
            AesGcm256.Seal(_senderKey, nonce, opusPacket, aad, output.Slice(StreamIdSize));
            return output.Length;
        }

        /// <summary>
        /// Seals one media fragment into <c>[streamId u32][ciphertext][tag 16]</c>. The caller puts the 10 byte media header
        /// in front, so the payload is <c>[track][flags][frameId][fragmentIndex][fragmentCount][sealed fragment]</c>.
        /// </summary>
        /// <param name="track">1 for camera video, 2 for screen share.</param>
        /// <param name="flags">Only bit 0 (key frame) may be set.</param>
        /// <param name="frameId">The frame id; it must increase per track and never reach <see cref="uint.MaxValue"/>.</param>
        /// <param name="fragmentIndex">This fragment's index, below <paramref name="fragmentCount"/>.</param>
        /// <param name="fragmentCount">The frame's fragment count, 1 to 64.</param>
        /// <param name="plainFragment">The plain fragment, 1 to 59980 bytes.</param>
        /// <param name="output">The destination, exactly 4 plus the fragment length plus 16 bytes.</param>
        /// <returns>The number of bytes written.</returns>
        /// <exception cref="ArgumentOutOfRangeException">A header field or the fragment length is out of range.</exception>
        /// <exception cref="ArgumentException">The destination has the wrong length.</exception>
        /// <exception cref="InvalidOperationException">The frame id repeats or reached <see cref="uint.MaxValue"/>; start a new epoch.</exception>
        public int SealMediaFragment(byte track, byte flags, uint frameId, ushort fragmentIndex, ushort fragmentCount, ReadOnlySpan<byte> plainFragment, Span<byte> output)
        {
            ObjectDisposedException.ThrowIf(_disposed, this);
            if (!IsValidHeader(track, flags, fragmentIndex, fragmentCount))
            {
                throw new ArgumentOutOfRangeException(nameof(track), "The media header is invalid.");
            }

            if (plainFragment.Length < 1 || plainFragment.Length > MaxPlainFragmentBytes)
            {
                throw new ArgumentOutOfRangeException(nameof(plainFragment), "A plain media fragment must be 1 to 59980 bytes.");
            }

            if (output.Length != StreamIdSize + plainFragment.Length + TagSize)
            {
                throw new ArgumentException("The destination must be the stream id, the ciphertext and the 16 byte tag.", nameof(output));
            }

            CheckFragment(track, frameId, fragmentIndex);
            Span<byte> header = stackalloc byte[VoiceProtocol.MediaHeaderSize];
            WriteHeader(header, track, flags, frameId, fragmentIndex, fragmentCount);
            Span<byte> nonce = stackalloc byte[NonceSize];
            BuildMediaNonce(_streamId, track, frameId, fragmentIndex, nonce);
            BinaryPrimitives.WriteUInt32BigEndian(output.Slice(0, StreamIdSize), _streamId);
            AesGcm256.Seal(_senderKey, nonce, plainFragment, header, output.Slice(StreamIdSize));
            return output.Length;
        }

        /// <summary>
        /// Opens a sealed audio payload (the bytes after the 4 byte sequence) from <paramref name="senderUserId"/>. Returns
        /// false on any authentication or length failure and never throws on bad input.
        /// </summary>
        /// <param name="payloadAfterSequence"><c>[streamId u32][ciphertext][tag 16]</c>.</param>
        /// <param name="sequence">The sequence number that prefixed the payload.</param>
        /// <param name="senderUserId">The sender the server stamped on the frame.</param>
        /// <param name="opusPacket">The destination for the Opus packet.</param>
        /// <param name="length">The Opus packet length when the payload authenticates.</param>
        /// <returns>True when the payload authenticates.</returns>
        public bool TryOpenAudio(ReadOnlySpan<byte> payloadAfterSequence, uint sequence, string senderUserId, Span<byte> opusPacket, out int length)
        {
            length = 0;
            if (_disposed || payloadAfterSequence.Length < StreamIdSize + 1 + TagSize || opusPacket.Length < 1)
            {
                return false;
            }

            int plainLength = payloadAfterSequence.Length - StreamIdSize - TagSize;
            if (plainLength > opusPacket.Length || !VoiceProtocol.IsValidId(senderUserId))
            {
                return false;
            }

            bool useSenderKey = string.Equals(senderUserId, _senderUserId, StringComparison.Ordinal);
            byte[] key = useSenderKey ? _senderKey : GC.AllocateUninitializedArray<byte>(KeySize, pinned: true);
            try
            {
                if (!useSenderKey)
                {
                    DeriveSenderKey(_channelKey, senderUserId, key);
                }

                uint streamId = BinaryPrimitives.ReadUInt32BigEndian(payloadAfterSequence.Slice(0, StreamIdSize));
                Span<byte> nonce = stackalloc byte[NonceSize];
                BuildAudioNonce(streamId, sequence, nonce);
                Span<byte> aad = stackalloc byte[5];
                BinaryPrimitives.WriteUInt32BigEndian(aad, sequence);
                aad[4] = 0;
                if (!AesGcm256.TryOpen(key, nonce, payloadAfterSequence.Slice(StreamIdSize), aad, opusPacket.Slice(0, plainLength)))
                {
                    return false;
                }

                length = plainLength;
                return true;
            }
            finally
            {
                if (!useSenderKey)
                {
                    CryptographicOperations.ZeroMemory(key);
                }
            }
        }

        /// <summary>
        /// Opens one sealed media fragment from <paramref name="senderUserId"/>. Returns false on any authentication or
        /// length failure and never throws on bad input.
        /// </summary>
        /// <param name="sealedFragment"><c>[streamId u32][ciphertext][tag 16]</c>.</param>
        /// <param name="senderUserId">The sender the server stamped on the frame.</param>
        /// <param name="metadata">The five fields from the media header.</param>
        /// <param name="plainFragment">The destination for the plain fragment.</param>
        /// <param name="length">The plain fragment length when it authenticates.</param>
        /// <returns>True when the fragment authenticates.</returns>
        public bool TryOpenMediaFragment(ReadOnlySpan<byte> sealedFragment, string senderUserId, MediaFragmentHeader metadata, Span<byte> plainFragment, out int length)
        {
            (byte track, byte flags, uint frameId, ushort fragmentIndex, ushort fragmentCount) = metadata;
            length = 0;
            if (_disposed || !IsValidHeader(track, flags, fragmentIndex, fragmentCount) || !VoiceProtocol.IsValidId(senderUserId))
            {
                return false;
            }

            if (!TryGetPlainLength(sealedFragment.Length, plainFragment.Length, out int plainLength))
            {
                return false;
            }

            bool useSenderKey = string.Equals(senderUserId, _senderUserId, StringComparison.Ordinal);
            byte[] key = useSenderKey ? _senderKey : GC.AllocateUninitializedArray<byte>(KeySize, pinned: true);
            try
            {
                if (!useSenderKey)
                {
                    DeriveSenderKey(_channelKey, senderUserId, key);
                }

                uint streamId = BinaryPrimitives.ReadUInt32BigEndian(sealedFragment.Slice(0, StreamIdSize));
                Span<byte> header = stackalloc byte[VoiceProtocol.MediaHeaderSize];
                WriteHeader(header, track, flags, frameId, fragmentIndex, fragmentCount);
                Span<byte> nonce = stackalloc byte[NonceSize];
                BuildMediaNonce(streamId, track, frameId, fragmentIndex, nonce);
                if (!AesGcm256.TryOpen(key, nonce, sealedFragment.Slice(StreamIdSize), header, plainFragment.Slice(0, plainLength)))
                {
                    return false;
                }

                length = plainLength;
                return true;
            }
            finally
            {
                if (!useSenderKey)
                {
                    CryptographicOperations.ZeroMemory(key);
                }
            }
        }

        /// <summary>
        /// Writes the 12 byte audio nonce: <c>[streamId u32][sequence u32][0x00000000]</c>. Exposed internally so tests can
        /// prove nonce uniqueness.
        /// </summary>
        internal static void BuildAudioNonce(uint streamId, uint sequence, Span<byte> nonce)
        {
            if (nonce.Length < NonceSize)
            {
                throw new ArgumentException("A GCM nonce must be 12 bytes long.", nameof(nonce));
            }

            BinaryPrimitives.WriteUInt32BigEndian(nonce.Slice(0, 4), streamId);
            BinaryPrimitives.WriteUInt32BigEndian(nonce.Slice(4, 4), sequence);
            BinaryPrimitives.WriteUInt32BigEndian(nonce.Slice(8, 4), 0);
        }

        /// <summary>Writes this cipher's 12 byte audio nonce for <paramref name="sequence"/>.</summary>
        internal void BuildAudioNonce(uint sequence, Span<byte> nonce)
        {
            BuildAudioNonce(_streamId, sequence, nonce);
        }

        internal static bool IsValidHeader(byte track, byte flags, ushort fragmentIndex, ushort fragmentCount)
        {
            return (track == VoiceProtocol.MediaTrackCamera || track == VoiceProtocol.MediaTrackScreen)
                && (flags & ~VoiceProtocol.MediaFlagKeyFrame) == 0
                && fragmentCount >= 1
                && fragmentCount <= VoiceProtocol.MaxMediaFragments
                && fragmentIndex < fragmentCount;
        }

        private static void BuildMediaNonce(uint streamId, byte track, uint frameId, ushort fragmentIndex, Span<byte> nonce)
        {
            BinaryPrimitives.WriteUInt32BigEndian(nonce.Slice(0, 4), streamId);
            BinaryPrimitives.WriteUInt32BigEndian(nonce.Slice(4, 4), frameId);
            BinaryPrimitives.WriteUInt16BigEndian(nonce.Slice(8, 2), fragmentIndex);
            nonce[10] = track;
            nonce[11] = 0;
        }

        private void CheckAudioSequence(uint sequence)
        {
            if (sequence == uint.MaxValue)
            {
                throw new InvalidOperationException("The sequence reached uint.MaxValue; start a new epoch with a new cipher and stream id.");
            }

            if (_lastSequence >= 0 && sequence <= (uint)_lastSequence)
            {
                throw new InvalidOperationException("A sequence must never repeat or go backwards on one stream; start a new epoch.");
            }

            _lastSequence = sequence;
        }

        private void CheckFragment(byte track, uint frameId, ushort fragmentIndex)
        {
            if (frameId == uint.MaxValue)
            {
                throw new InvalidOperationException("The frame id reached uint.MaxValue; start a new epoch with a new cipher and stream id.");
            }

            long lastFrame = _lastFrameIds[track];
            if (lastFrame >= 0 && frameId < (uint)lastFrame)
            {
                throw new InvalidOperationException("A frame id must never go backwards on one stream; start a new epoch.");
            }

            if (lastFrame >= 0 && frameId == (uint)lastFrame && fragmentIndex <= _lastFragmentIndexes[track])
            {
                throw new InvalidOperationException("A fragment index must never repeat on one frame; start a new epoch.");
            }

            _lastFrameIds[track] = frameId;
            _lastFragmentIndexes[track] = fragmentIndex;
        }

        private static void DeriveSenderKey(ReadOnlySpan<byte> channelKey, string senderUserId, Span<byte> output)
        {
            byte[] senderId = Encoding.ASCII.GetBytes(senderUserId);
            byte[] info = new byte[SenderLabel.Length + 1 + senderId.Length];
            try
            {
                SenderLabel.CopyTo(info, 0);
                info[SenderLabel.Length] = 0;
                senderId.CopyTo(info, SenderLabel.Length + 1);
                Hkdf.DeriveSha256(channelKey, ReadOnlySpan<byte>.Empty, info, output);
            }
            finally
            {
                CryptographicOperations.ZeroMemory(senderId);
                CryptographicOperations.ZeroMemory(info);
            }
        }

        private static bool TryGetPlainLength(int sealedLength, int capacity, out int plainLength)
        {
            if (sealedLength < StreamIdSize + 1 + TagSize)
            {
                plainLength = 0;
                return false;
            }

            plainLength = sealedLength - StreamIdSize - TagSize;
            if (plainLength > MaxPlainFragmentBytes || capacity < plainLength)
            {
                return false;
            }
            return true;
        }

        private static void WriteHeader(Span<byte> header, byte track, byte flags, uint frameId, ushort fragmentIndex, ushort fragmentCount)
        {
            header[0] = track;
            header[1] = flags;
            BinaryPrimitives.WriteUInt32BigEndian(header.Slice(2, 4), frameId);
            BinaryPrimitives.WriteUInt16BigEndian(header.Slice(6, 2), fragmentIndex);
            BinaryPrimitives.WriteUInt16BigEndian(header.Slice(8, 2), fragmentCount);
        }
    }
}
