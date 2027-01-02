// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Buffers.Binary;

namespace AnointedAutomation.Cryptography
{

    /// <summary>
    /// Reads the big-endian wire integers and length-prefixed byte strings of the message envelope. No read throws;
    /// every read returns false when the input is too short or a length prefix exceeds the bytes that remain.
    /// </summary>
    internal ref struct WireReader
    {
        private readonly ReadOnlySpan<byte> buffer;
        private int position;

        internal WireReader(ReadOnlySpan<byte> buffer)
        {
            this.buffer = buffer;
            position = 0;
        }

        internal int Position
        {
            get
            {
                return position;
            }
        }

        internal int Remaining
        {
            get
            {
                return buffer.Length - position;
            }
        }

        internal bool TryReadBytes(int length, out ReadOnlySpan<byte> value)
        {
            value = default;
            if (length < 0 || buffer.Length - position < length)
            {
                return false;
            }

            value = buffer.Slice(position, length);
            position += length;
            return true;
        }

        internal bool TryReadByteString(out ReadOnlySpan<byte> value)
        {
            value = default;
            if (!TryReadU8(out byte length))
            {
                return false;
            }

            return TryReadBytes(length, out value);
        }

        internal bool TryReadLongByteString(out ReadOnlySpan<byte> value)
        {
            value = default;
            if (!TryReadU32(out uint length) || length > int.MaxValue)
            {
                return false;
            }

            return TryReadBytes((int)length, out value);
        }

        internal bool TryReadU16(out ushort value)
        {
            value = 0;
            if (buffer.Length - position < 2)
            {
                return false;
            }

            value = BinaryPrimitives.ReadUInt16BigEndian(buffer.Slice(position));
            position += 2;
            return true;
        }

        internal bool TryReadU32(out uint value)
        {
            value = 0;
            if (buffer.Length - position < 4)
            {
                return false;
            }

            value = BinaryPrimitives.ReadUInt32BigEndian(buffer.Slice(position));
            position += 4;
            return true;
        }

        internal bool TryReadU64(out ulong value)
        {
            value = 0;
            if (buffer.Length - position < 8)
            {
                return false;
            }

            value = BinaryPrimitives.ReadUInt64BigEndian(buffer.Slice(position));
            position += 8;
            return true;
        }

        internal bool TryReadU8(out byte value)
        {
            value = 0;
            if (buffer.Length - position < 1)
            {
                return false;
            }

            value = buffer[position];
            position++;
            return true;
        }
    }
}
