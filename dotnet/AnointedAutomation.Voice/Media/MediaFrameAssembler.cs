// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Buffers.Binary;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Text;

namespace AnointedAutomation.Voice.Media
{
    /// <summary>
    /// Reassembles the encrypted media frames a listener receives into whole plain frames. Fragments are collected per
    /// sender, track and frame id and decrypted as they arrive; a frame is returned only when every fragment arrived and
    /// authenticated. At most four incomplete frames are held per sender and track (the oldest is dropped), a frame with a
    /// larger id completing drops older incomplete frames, and one failed fragment drops its frame. The relay never uses
    /// this type.
    /// </summary>
    public sealed class MediaFrameAssembler : IDisposable
    {
        /// <summary>Incomplete frames held per sender and track.</summary>
        public const int MaxIncompleteFrames = 4;

        private readonly byte[] _channelKey;
        private readonly object _gate = new object();
        private readonly Dictionary<string, MediaCipher> _ciphers = new Dictionary<string, MediaCipher>(StringComparer.Ordinal);
        private readonly Dictionary<string, List<PartialFrame>> _pending = new Dictionary<string, List<PartialFrame>>(StringComparer.Ordinal);
        private bool _disposed;

        /// <summary>Creates an assembler for the voice channel key of one epoch.</summary>
        /// <param name="voiceChannelKey32">The 32 byte voice channel key of the current epoch.</param>
        /// <exception cref="ArgumentException">The key is not 32 bytes.</exception>
        public MediaFrameAssembler(ReadOnlySpan<byte> voiceChannelKey32)
        {
            if (voiceChannelKey32.Length != MediaCipher.KeySize)
            {
                throw new ArgumentException("A voice channel key must be 32 bytes.", nameof(voiceChannelKey32));
            }

            _channelKey = GC.AllocateUninitializedArray<byte>(MediaCipher.KeySize, pinned: true);
            voiceChannelKey32.CopyTo(_channelKey);
        }

        /// <summary>True when the last frame returned by <see cref="Add"/> was marked as a key frame.</summary>
        public bool KeyFrame { get; private set; }

        /// <summary>
        /// Adds one MediaOut payload. Returns true when it completed a whole plain frame, which is then in
        /// <paramref name="frame"/> with its sender, track and frame id. Never throws on malformed input.
        /// </summary>
        /// <param name="payloadFromMediaOut">The MediaOut payload: <c>[senderIdLength][senderId][media payload]</c>.</param>
        /// <param name="frame">The assembled plain frame when one completed; otherwise null.</param>
        /// <param name="senderId">The sender of the completed frame; otherwise null.</param>
        /// <param name="track">The track of the completed frame; otherwise 0.</param>
        /// <param name="frameId">The frame id of the completed frame; otherwise 0.</param>
        /// <returns>True when a frame completed.</returns>
        public bool Add(ReadOnlySpan<byte> payloadFromMediaOut, out byte[]? frame, out string? senderId, out byte track, out uint frameId)
        {
            frame = null;
            senderId = null;
            track = 0;
            frameId = 0;
            if (_disposed || !VoiceProtocol.TryParseMediaOut(payloadFromMediaOut, out int idLength, out int clientOffset))
            {
                return false;
            }

            ReadOnlySpan<byte> client = payloadFromMediaOut.Slice(clientOffset);
            if (!VoiceProtocol.IsValidMediaPayload(client))
            {
                return false;
            }

            byte frameTrack = client[0];
            byte flags = client[1];
            uint frameNumber = BinaryPrimitives.ReadUInt32BigEndian(client.Slice(2, 4));
            ushort fragmentIndex = BinaryPrimitives.ReadUInt16BigEndian(client.Slice(6, 2));
            ushort fragmentCount = BinaryPrimitives.ReadUInt16BigEndian(client.Slice(8, 2));
            ReadOnlySpan<byte> sealedFragment = client.Slice(VoiceProtocol.MediaHeaderSize);
            if (sealedFragment.Length < MediaCipher.StreamIdSize + 1 + MediaCipher.TagSize)
            {
                return false;
            }

            uint streamId = BinaryPrimitives.ReadUInt32BigEndian(sealedFragment.Slice(0, MediaCipher.StreamIdSize));
            string sender = Encoding.ASCII.GetString(payloadFromMediaOut.Slice(1, idLength));
            string pendingKey = PendingKey(sender, frameTrack);

            lock (_gate)
            {
                if (_disposed)
                {
                    return false;
                }

                MediaCipher cipher = CipherForLocked(sender, streamId);
                byte[] plain = new byte[sealedFragment.Length - MediaCipher.StreamIdSize - MediaCipher.TagSize];
                if (!cipher.TryOpenMediaFragment(sealedFragment, sender, frameTrack, flags, frameNumber, fragmentIndex, fragmentCount, plain, out int plainLength))
                {
                    CryptographicOperations.ZeroMemory(plain);
                    return false;
                }

                List<PartialFrame>? pending;
                if (!_pending.TryGetValue(pendingKey, out pending))
                {
                    pending = new List<PartialFrame>();
                    _pending[pendingKey] = pending;
                }

                PartialFrame? partial = null;
                for (int i = 0; i < pending.Count; i++)
                {
                    if (pending[i].FrameId == frameNumber)
                    {
                        partial = pending[i];
                        break;
                    }
                }

                if (partial == null)
                {
                    while (pending.Count >= MaxIncompleteFrames)
                    {
                        pending[0].Clear();
                        pending.RemoveAt(0);
                    }

                    partial = new PartialFrame(frameNumber, flags, fragmentCount);
                    pending.Add(partial);
                }
                else if (partial.Count != fragmentCount)
                {
                    // A frame has one fragment count: a later fragment that disagrees is malformed and must be rejected
                    // before it indexes the fragment slots the first fragment sized.
                    CryptographicOperations.ZeroMemory(plain);
                    return false;
                }

                if (partial.Fragments[fragmentIndex] != null)
                {
                    CryptographicOperations.ZeroMemory(plain);
                    return false;
                }

                partial.Fragments[fragmentIndex] = plain;
                partial.Received++;
                partial.TotalLength += plainLength;
                if (partial.Received < partial.Count)
                {
                    return false;
                }

                byte[] assembled = new byte[partial.TotalLength];
                int offset = 0;
                for (int i = 0; i < partial.Count; i++)
                {
                    byte[]? part = partial.Fragments[i];
                    if (part == null)
                    {
                        partial.Clear();
                        pending.Remove(partial);
                        DropEarlierLocked(pendingKey, frameNumber);
                        CryptographicOperations.ZeroMemory(assembled);
                        return false;
                    }

                    Buffer.BlockCopy(part, 0, assembled, offset, part.Length);
                    offset += part.Length;
                }

                byte flagsOfFrame = partial.Flags;
                partial.Clear();
                pending.Remove(partial);
                DropEarlierLocked(pendingKey, frameNumber);
                if (pending.Count == 0)
                {
                    _pending.Remove(pendingKey);
                }

                frame = assembled;
                senderId = sender;
                track = frameTrack;
                frameId = frameNumber;
                KeyFrame = (flagsOfFrame & VoiceProtocol.MediaFlagKeyFrame) != 0;
                return true;
            }
        }

        /// <summary>Zeroes the channel key and every incomplete fragment. The assembler cannot be used afterwards.</summary>
        public void Dispose()
        {
            lock (_gate)
            {
                if (_disposed)
                {
                    return;
                }

                _disposed = true;
                foreach (KeyValuePair<string, List<PartialFrame>> pair in _pending)
                {
                    for (int i = 0; i < pair.Value.Count; i++)
                    {
                        pair.Value[i].Clear();
                    }
                }

                _pending.Clear();
                foreach (MediaCipher cipher in _ciphers.Values)
                {
                    cipher.Dispose();
                }

                _ciphers.Clear();
                CryptographicOperations.ZeroMemory(_channelKey);
            }
        }

        private MediaCipher CipherForLocked(string senderId, uint streamId)
        {
            MediaCipher? cipher;
            if (_ciphers.TryGetValue(senderId, out cipher))
            {
                if (cipher.StreamId == streamId)
                {
                    return cipher;
                }

                cipher.Dispose();
                _ciphers.Remove(senderId);
                DropSenderLocked(senderId);
            }

            cipher = new MediaCipher(_channelKey, senderId, streamId);
            _ciphers[senderId] = cipher;
            return cipher;
        }

        private void DropSenderLocked(string senderId)
        {
            string prefix = senderId + "\0";
            List<string> keys = new List<string>();
            foreach (string key in _pending.Keys)
            {
                if (key.StartsWith(prefix, StringComparison.Ordinal))
                {
                    keys.Add(key);
                }
            }

            for (int i = 0; i < keys.Count; i++)
            {
                List<PartialFrame> partials = _pending[keys[i]];
                for (int j = 0; j < partials.Count; j++)
                {
                    partials[j].Clear();
                }

                _pending.Remove(keys[i]);
            }
        }

        private void DropEarlierLocked(string pendingKey, uint frameId)
        {
            List<PartialFrame>? pending;
            if (!_pending.TryGetValue(pendingKey, out pending))
            {
                return;
            }

            for (int i = pending.Count - 1; i >= 0; i--)
            {
                if (pending[i].FrameId < frameId)
                {
                    pending[i].Clear();
                    pending.RemoveAt(i);
                }
            }
        }

        private static string PendingKey(string senderId, byte track)
        {
            return senderId + "\0" + (char)track;
        }

        private sealed class PartialFrame
        {
            internal PartialFrame(uint frameId, byte flags, int count)
            {
                FrameId = frameId;
                Flags = flags;
                Count = count;
                Fragments = new byte[count][];
            }

            internal uint FrameId { get; }

            internal byte Flags { get; }

            internal int Count { get; }

            internal byte[]?[] Fragments { get; }

            internal int Received { get; set; }

            internal int TotalLength { get; set; }

            internal void Clear()
            {
                for (int i = 0; i < Fragments.Length; i++)
                {
                    byte[]? fragment = Fragments[i];
                    if (fragment != null)
                    {
                        CryptographicOperations.ZeroMemory(fragment);
                        Fragments[i] = null;
                    }
                }

                Received = 0;
                TotalLength = 0;
            }
        }
    }
}
