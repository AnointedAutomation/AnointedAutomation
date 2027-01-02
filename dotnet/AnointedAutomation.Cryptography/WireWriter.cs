// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Buffers.Binary;

namespace AnointedAutomation.Cryptography
{

    /// <summary>
    /// Writes the big-endian wire integers and length-prefixed byte strings of the message envelope into a fixed span.
    /// Every write reports whether it fit instead of throwing.
    /// </summary>
    internal ref struct WireWriter
    {
        private readonly Span<byte> buffer;
        private int position;

        internal WireWriter(Span<byte> buffer)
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

        internal bool TryWriteBytes(ReadOnlySpan<byte> value)
        {
            if (buffer.Length - position < value.Length)
            {
                return false;
            }

            value.CopyTo(buffer.Slice(position));
            position += value.Length;
            return true;
        }

        internal bool TryWriteByteString(ReadOnlySpan<byte> value)
        {
            if (value.Length > byte.MaxValue || !TryWriteU8((byte)value.Length))
            {
                return false;
            }

            return TryWriteBytes(value);
        }

        internal bool TryWriteLongByteString(ReadOnlySpan<byte> value)
        {
            if (!TryWriteU32((uint)value.Length))
            {
                return false;
            }

            return TryWriteBytes(value);
        }

        internal bool TryWriteU16(ushort value)
        {
            if (buffer.Length - position < 2)
            {
                return false;
            }

            BinaryPrimitives.WriteUInt16BigEndian(buffer.Slice(position), value);
            position += 2;
            return true;
        }

        internal bool TryWriteU32(uint value)
        {
            if (buffer.Length - position < 4)
            {
                return false;
            }

            BinaryPrimitives.WriteUInt32BigEndian(buffer.Slice(position), value);
            position += 4;
            return true;
        }

        internal bool TryWriteU64(ulong value)
        {
            if (buffer.Length - position < 8)
            {
                return false;
            }

            BinaryPrimitives.WriteUInt64BigEndian(buffer.Slice(position), value);
            position += 8;
            return true;
        }

        internal bool TryWriteU8(byte value)
        {
            if (buffer.Length - position < 1)
            {
                return false;
            }

            buffer[position] = value;
            position++;
            return true;
        }
    }
}
