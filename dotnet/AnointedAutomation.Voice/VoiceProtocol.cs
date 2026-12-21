// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Coded by Takeria Thompson
using System;
using System.Buffers.Binary;
using System.IO;
using System.Threading;
using System.Threading.Tasks;

namespace AnointedAutomation.Voice
{
    /// <summary>
    /// Wire constants, id rules and frame builders shared by the server and the clients.
    /// Frame: [type: 1 byte][payload length: 2 bytes big endian][payload]. Validation never throws.
    /// </summary>
    public static class VoiceProtocol
    {
        /// <summary>Bytes in a frame header.</summary>
        public const int HeaderSize = 3;

        /// <summary>Largest AudioOut payload: id length byte, longest id, audio payload.</summary>
        public const int MaxAudioOutPayload = 1 + MaxIdLength + MaxAudioPayload;

        /// <summary>Largest client audio payload: sequence plus the largest Opus packet.</summary>
        public const int MaxAudioPayload = SequenceSize + MaxOpusBytes;

        /// <summary>Largest control secret.</summary>
        public const int MaxControlSecretBytes = 256;

        /// <summary>Longest user or room id.</summary>
        public const int MaxIdLength = 128;

        /// <summary>Largest plain media fragment a media payload carries.</summary>
        public const int MaxMediaFragmentBytes = 60000;

        /// <summary>Most fragments one media frame may be split into.</summary>
        public const int MaxMediaFragments = 64;

        /// <summary>Largest MediaOut payload: id length byte, longest id, media payload.</summary>
        public const int MaxMediaOutPayload = 1 + MaxIdLength + MaxMediaPayload;

        /// <summary>Largest client media payload: the header plus the largest fragment.</summary>
        public const int MaxMediaPayload = MediaHeaderSize + MaxMediaFragmentBytes;

        /// <summary>Largest Opus packet allowed (RFC 6716 maximum).</summary>
        public const int MaxOpusBytes = 1275;

        /// <summary>Largest payload any frame can carry (the 2 byte length).</summary>
        public const int MaxPayload = ushort.MaxValue;

        /// <summary>Largest ping payload.</summary>
        public const int MaxPingBytes = 16;

        /// <summary>Largest token in a Hello frame.</summary>
        public const int MaxTokenBytes = 1024;

        /// <summary>The flags bit that marks a media frame as a key frame.</summary>
        public const byte MediaFlagKeyFrame = 0x01;

        /// <summary>Bytes in a media payload header: track, flags, frame id, fragment index and fragment count.</summary>
        public const int MediaHeaderSize = 10;

        /// <summary>The track value of a camera video media payload.</summary>
        public const byte MediaTrackCamera = 1;

        /// <summary>The track value of a screen share media payload.</summary>
        public const byte MediaTrackScreen = 2;

        /// <summary>Smallest control secret.</summary>
        public const int MinControlSecretBytes = 32;

        /// <summary>Bytes of the sequence number that prefixes every audio payload.</summary>
        public const int SequenceSize = 4;

        /// <summary>
        /// Builds the AudioOut frame the server forwards: the sender id is stamped by the server from the validated token,
        /// never taken from the client. One array is built per incoming frame and shared, read only, by every listener queue.
        /// </summary>
        public static byte[] BuildAudioOut(byte[] senderIdAscii, ReadOnlySpan<byte> clientAudioPayload)
        {
            int payloadLength = 1 + senderIdAscii.Length + clientAudioPayload.Length;
            byte[] frame = new byte[HeaderSize + payloadLength];
            WriteHeader(frame, VoiceFrameType.AudioOut, payloadLength);
            frame[HeaderSize] = (byte)senderIdAscii.Length;
            senderIdAscii.CopyTo(frame, HeaderSize + 1);
            clientAudioPayload.CopyTo(frame.AsSpan(HeaderSize + 1 + senderIdAscii.Length));
            return frame;
        }

        /// <summary>Builds a whole frame (header plus payload) in a new array.</summary>
        public static byte[] BuildFrame(VoiceFrameType type, ReadOnlySpan<byte> payload)
        {
            if (payload.Length > MaxPayload)
            {
                throw new ArgumentOutOfRangeException(nameof(payload), "Frame payload is larger than 65535 bytes.");
            }
            byte[] frame = new byte[HeaderSize + payload.Length];
            WriteHeader(frame, type, payload.Length);
            payload.CopyTo(frame.AsSpan(HeaderSize));
            return frame;
        }

        /// <summary>
        /// Builds the MediaOut frame the server forwards: the sender id is stamped by the server from the validated token,
        /// never taken from the client. The client media payload is copied unchanged.
        /// </summary>
        public static byte[] BuildMediaOut(byte[] senderIdAscii, ReadOnlySpan<byte> clientPayload)
        {
            int payloadLength = 1 + senderIdAscii.Length + clientPayload.Length;
            byte[] frame = new byte[HeaderSize + payloadLength];
            WriteHeader(frame, VoiceFrameType.MediaOut, payloadLength);
            frame[HeaderSize] = (byte)senderIdAscii.Length;
            senderIdAscii.CopyTo(frame, HeaderSize + 1);
            clientPayload.CopyTo(frame.AsSpan(HeaderSize + 1 + senderIdAscii.Length));
            return frame;
        }

        /// <summary>True when an audio payload length carries a sequence and 1 to 1275 Opus bytes.</summary>
        public static bool IsValidAudioPayloadLength(int length)
        {
            return length > SequenceSize && length <= MaxAudioPayload;
        }

        /// <summary>
        /// True when the id is 1 to 128 characters of [A-Za-z0-9] or one of ':', '_', '-', '.', '@'.
        /// Ids are opaque to the server: party, guild, proximity and room slug ids all fit.
        /// '|' (the token field separator) is never allowed, so an id cannot forge token fields.
        /// </summary>
        public static bool IsValidId(string? id)
        {
            if (id == null || id.Length == 0 || id.Length > MaxIdLength)
            {
                return false;
            }
            for (int i = 0; i < id.Length; i++)
            {
                char c = id[i];
                if (!IsIdCharacter(c))
                {
                    return false;
                }
            }
            return true;
        }

        /// <summary>
        /// True when a media payload is well formed: track 1 (camera) or 2 (screen), only the key-frame flag set, a
        /// fragment count of 1 to 64 with the index below it, and a fragment of 1 to 60000 bytes. Never throws.
        /// </summary>
        public static bool IsValidMediaPayload(ReadOnlySpan<byte> payload)
        {
            if (payload.Length <= MediaHeaderSize || payload.Length > MaxMediaPayload)
            {
                return false;
            }
            byte track = payload[0];
            if (track != MediaTrackCamera && track != MediaTrackScreen)
            {
                return false;
            }
            if ((payload[1] & ~MediaFlagKeyFrame) != 0)
            {
                return false;
            }
            ushort fragmentIndex = BinaryPrimitives.ReadUInt16BigEndian(payload.Slice(6, 2));
            ushort fragmentCount = BinaryPrimitives.ReadUInt16BigEndian(payload.Slice(8, 2));
            if (fragmentCount < 1 || fragmentCount > MaxMediaFragments || fragmentIndex >= fragmentCount)
            {
                return false;
            }
            int fragmentLength = payload.Length - MediaHeaderSize;
            return fragmentLength >= 1 && fragmentLength <= MaxMediaFragmentBytes;
        }

        /// <summary>Largest payload a client may send for a frame type, or -1 when the type is not allowed from a client.</summary>
        public static int MaxClientPayload(VoiceFrameType type)
        {
            switch (type)
            {
                case VoiceFrameType.Hello: return MaxTokenBytes;
                case VoiceFrameType.Audio: return MaxAudioPayload;
                case VoiceFrameType.Media: return MaxMediaPayload;
                case VoiceFrameType.Ping: return MaxPingBytes;
                case VoiceFrameType.ControlHello: return MaxControlSecretBytes;
                case VoiceFrameType.Control: return MaxPayload;
                default: return -1;
            }
        }

        /// <summary>
        /// Reads exactly count bytes. Returns false on a clean end of stream before the bytes arrived.
        /// I/O errors and cancellation surface as exceptions to the one catch around each connection loop.
        /// </summary>
        public static async Task<bool> ReadExactAsync(Stream stream, byte[] buffer, int offset, int count, CancellationToken cancellationToken)
        {
            int read = 0;
            while (read < count)
            {
                int n = await stream.ReadAsync(buffer.AsMemory(offset + read, count - read), cancellationToken).ConfigureAwait(false);
                if (n == 0)
                {
                    return false;
                }
                read += n;
            }
            return true;
        }

        /// <summary>
        /// Splits an AudioOut payload. Returns false (no throw) when it is too short or the id length does not fit.
        /// </summary>
        public static bool TryParseAudioOut(ReadOnlySpan<byte> payload, out int senderIdLength, out uint sequence, out int opusOffset)
        {
            senderIdLength = 0;
            sequence = 0;
            opusOffset = 0;
            if (payload.Length < 1)
            {
                return false;
            }
            int idLength = payload[0];
            if (idLength == 0 || idLength > MaxIdLength || payload.Length <= 1 + idLength + SequenceSize)
            {
                return false;
            }
            senderIdLength = idLength;
            sequence = BinaryPrimitives.ReadUInt32BigEndian(payload.Slice(1 + idLength, SequenceSize));
            opusOffset = 1 + idLength + SequenceSize;
            return true;
        }

        /// <summary>
        /// Splits a MediaOut payload. Returns false (no throw) when it is too short, the id length does not fit or no
        /// media payload follows.
        /// </summary>
        public static bool TryParseMediaOut(ReadOnlySpan<byte> payload, out int senderIdLength, out int clientOffset)
        {
            senderIdLength = 0;
            clientOffset = 0;
            if (payload.Length < 2)
            {
                return false;
            }
            int idLength = payload[0];
            if (idLength == 0 || idLength > MaxIdLength || payload.Length <= 1 + idLength + MediaHeaderSize)
            {
                return false;
            }
            senderIdLength = idLength;
            clientOffset = 1 + idLength;
            return true;
        }

        /// <summary>Writes a header into the first 3 bytes of the destination.</summary>
        public static void WriteHeader(Span<byte> destination, VoiceFrameType type, int payloadLength)
        {
            destination[0] = (byte)type;
            BinaryPrimitives.WriteUInt16BigEndian(destination.Slice(1, 2), (ushort)payloadLength);
        }

        private static bool IsIdCharacter(char c)
        {
            return char.IsAsciiLetterOrDigit(c) || c == ':' || c == '_' || c == '-' || c == '.' || c == '@';
        }
    }
}
