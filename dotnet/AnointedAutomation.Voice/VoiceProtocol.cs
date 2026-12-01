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

        /// <summary>Largest Opus packet allowed (RFC 6716 maximum).</summary>
        public const int MaxOpusBytes = 1275;

        /// <summary>Bytes of the sequence number that prefixes every audio payload.</summary>
        public const int SequenceSize = 4;

        /// <summary>Largest client audio payload: sequence plus the largest Opus packet.</summary>
        public const int MaxAudioPayload = SequenceSize + MaxOpusBytes;

        /// <summary>Largest token in a Hello frame.</summary>
        public const int MaxTokenBytes = 1024;

        /// <summary>Smallest control secret.</summary>
        public const int MinControlSecretBytes = 32;

        /// <summary>Largest control secret.</summary>
        public const int MaxControlSecretBytes = 256;

        /// <summary>Largest ping payload.</summary>
        public const int MaxPingBytes = 16;

        /// <summary>Largest payload any frame can carry (the 2 byte length).</summary>
        public const int MaxPayload = ushort.MaxValue;

        /// <summary>Longest user or room id.</summary>
        public const int MaxIdLength = 128;

        /// <summary>Largest AudioOut payload: id length byte, longest id, audio payload.</summary>
        public const int MaxAudioOutPayload = 1 + MaxIdLength + MaxAudioPayload;

        /// <summary>
        /// True when the id is 1 to 128 characters of [A-Za-z0-9] or one of ':', '_', '-', '.', '@'.
        /// Ids are opaque to the server: Perilous party, guild and proximity ids and Anointed room slugs all fit.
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
                bool ok = (c >= 'a' && c <= 'z') || (c >= 'A' && c <= 'Z') || (c >= '0' && c <= '9')
                    || c == ':' || c == '_' || c == '-' || c == '.' || c == '@';
                if (!ok)
                {
                    return false;
                }
            }
            return true;
        }

        /// <summary>Largest payload a client may send for a frame type, or -1 when the type is not allowed from a client.</summary>
        public static int MaxClientPayload(VoiceFrameType type)
        {
            switch (type)
            {
                case VoiceFrameType.Hello: return MaxTokenBytes;
                case VoiceFrameType.Audio: return MaxAudioPayload;
                case VoiceFrameType.Ping: return MaxPingBytes;
                case VoiceFrameType.ControlHello: return MaxControlSecretBytes;
                case VoiceFrameType.Control: return MaxPayload;
                default: return -1;
            }
        }

        /// <summary>True when an audio payload length carries a sequence and 1 to 1275 Opus bytes.</summary>
        public static bool IsValidAudioPayloadLength(int length)
        {
            return length > SequenceSize && length <= MaxAudioPayload;
        }

        /// <summary>Writes a header into the first 3 bytes of the destination.</summary>
        public static void WriteHeader(Span<byte> destination, VoiceFrameType type, int payloadLength)
        {
            destination[0] = (byte)type;
            BinaryPrimitives.WriteUInt16BigEndian(destination.Slice(1, 2), (ushort)payloadLength);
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
    }
}
