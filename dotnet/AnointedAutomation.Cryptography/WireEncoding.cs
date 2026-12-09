// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Buffers.Binary;

namespace AnointedAutomation.Cryptography
{
    /// <summary>
    /// Text encodings for keys and wire values: padded standard base64, lower case hexadecimal, and the strict decoding
    /// rules that reject whitespace, missing padding, non-canonical trailing bits and odd length hex.
    /// </summary>
    public static class WireEncoding
    {
        private const string Base64Alphabet = "ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789+/";

        /// <summary>
        /// Encodes bytes as padded standard base64.
        /// </summary>
        /// <param name="bytes">The bytes to encode.</param>
        /// <returns>The base64 text.</returns>
        public static string ToBase64(ReadOnlySpan<byte> bytes)
        {
            return Convert.ToBase64String(bytes);
        }

        /// <summary>
        /// Decodes padded standard base64, rejecting whitespace, a length that is not a multiple of four, characters
        /// outside the standard alphabet, missing padding and non-zero trailing bits.
        /// </summary>
        /// <param name="value">The base64 text.</param>
        /// <param name="bytes">The decoded bytes, or an empty array on failure.</param>
        /// <returns>True when the text is canonical standard base64.</returns>
        public static bool TryFromBase64Strict(string value, out byte[] bytes)
        {
            bytes = Array.Empty<byte>();
            if (value == null || value.Length % 4 != 0)
            {
                return false;
            }

            if (value.Length == 0)
            {
                return true;
            }

            int padding = 0;
            if (value[value.Length - 1] == '=')
            {
                padding = 1;
                if (value.Length > 1 && value[value.Length - 2] == '=')
                {
                    padding = 2;
                }
            }
            else if (value.Length > 1 && value[value.Length - 2] == '=')
            {
                return false;
            }

            int dataLength = value.Length - padding;
            for (int index = 0; index < dataLength; index++)
            {
                if (DecodeBase64Character(value[index]) < 0)
                {
                    return false;
                }
            }

            if (dataLength != value.Length)
            {
                for (int index = dataLength; index < value.Length; index++)
                {
                    if (value[index] != '=')
                    {
                        return false;
                    }
                }
            }

            if (padding == 1)
            {
                if ((DecodeBase64Character(value[value.Length - 2]) & 0x03) != 0)
                {
                    return false;
                }
            }
            else if (padding == 2)
            {
                if ((DecodeBase64Character(value[value.Length - 3]) & 0x0f) != 0)
                {
                    return false;
                }
            }

            byte[] decoded = new byte[(value.Length / 4 * 3) - padding];
            int source = 0;
            int destination = 0;
            while (source + 4 <= dataLength)
            {
                int a = DecodeBase64Character(value[source]);
                int b = DecodeBase64Character(value[source + 1]);
                int c = DecodeBase64Character(value[source + 2]);
                int d = DecodeBase64Character(value[source + 3]);
                decoded[destination] = (byte)((a << 2) | (b >> 4));
                decoded[destination + 1] = (byte)((b << 4) | (c >> 2));
                decoded[destination + 2] = (byte)((c << 6) | d);
                source += 4;
                destination += 3;
            }

            if (dataLength - source == 2)
            {
                int a = DecodeBase64Character(value[source]);
                int b = DecodeBase64Character(value[source + 1]);
                decoded[destination] = (byte)((a << 2) | (b >> 4));
            }
            else if (dataLength - source == 3)
            {
                int a = DecodeBase64Character(value[source]);
                int b = DecodeBase64Character(value[source + 1]);
                int c = DecodeBase64Character(value[source + 2]);
                decoded[destination] = (byte)((a << 2) | (b >> 4));
                decoded[destination + 1] = (byte)((b << 4) | (c >> 2));
            }

            bytes = decoded;
            return true;
        }

        /// <summary>
        /// Encodes bytes as lower case hexadecimal without a prefix.
        /// </summary>
        /// <param name="bytes">The bytes to encode.</param>
        /// <returns>The hexadecimal text.</returns>
        public static string ToHex(ReadOnlySpan<byte> bytes)
        {
            return Convert.ToHexStringLower(bytes);
        }

        /// <summary>
        /// Decodes hexadecimal text of either case, rejecting an odd length or a character that is not a hex digit.
        /// </summary>
        /// <param name="value">The hexadecimal text.</param>
        /// <param name="bytes">The decoded bytes, or an empty array on failure.</param>
        /// <returns>True when the text decodes.</returns>
        public static bool TryFromHex(string value, out byte[] bytes)
        {
            bytes = Array.Empty<byte>();
            if (value == null || value.Length % 2 != 0)
            {
                return false;
            }

            byte[] decoded = new byte[value.Length / 2];
            for (int index = 0; index < decoded.Length; index++)
            {
                int high = DecodeHexCharacter(value[index * 2]);
                int low = DecodeHexCharacter(value[(index * 2) + 1]);
                if (high < 0 || low < 0)
                {
                    return false;
                }

                decoded[index] = (byte)((high << 4) | low);
            }

            bytes = decoded;
            return true;
        }

        private static int DecodeBase64Character(char character)
        {
            if (character >= 'A' && character <= 'Z')
            {
                return character - 'A';
            }

            if (character >= 'a' && character <= 'z')
            {
                return (character - 'a') + 26;
            }

            if (character >= '0' && character <= '9')
            {
                return (character - '0') + 52;
            }

            if (character == '+')
            {
                return 62;
            }

            if (character == '/')
            {
                return 63;
            }

            return -1;
        }

        private static int DecodeHexCharacter(char character)
        {
            if (character >= '0' && character <= '9')
            {
                return character - '0';
            }

            if (character >= 'a' && character <= 'f')
            {
                return (character - 'a') + 10;
            }

            if (character >= 'A' && character <= 'F')
            {
                return (character - 'A') + 10;
            }

            return -1;
        }
    }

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
            if (value.Length > byte.MaxValue || TryWriteU8((byte)value.Length) == false)
            {
                return false;
            }

            return TryWriteBytes(value);
        }

        internal bool TryWriteLongByteString(ReadOnlySpan<byte> value)
        {
            if (TryWriteU32((uint)value.Length) == false)
            {
                return false;
            }

            return TryWriteBytes(value);
        }
    }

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
            if (TryReadU8(out byte length) == false)
            {
                return false;
            }

            return TryReadBytes(length, out value);
        }

        internal bool TryReadLongByteString(out ReadOnlySpan<byte> value)
        {
            value = default;
            if (TryReadU32(out uint length) == false || length > int.MaxValue)
            {
                return false;
            }

            return TryReadBytes((int)length, out value);
        }
    }
}
