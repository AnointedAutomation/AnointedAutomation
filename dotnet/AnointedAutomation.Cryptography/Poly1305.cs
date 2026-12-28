// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Buffers.Binary;

namespace AnointedAutomation.Cryptography
{
    /// <summary>
    /// The Poly1305 one-time authenticator from RFC 8439 section 2.5, in the 26 bit limb form. The key is used once;
    /// <see cref="ChaChaPolyAead"/> derives a fresh key for every message and never exposes this type's key handling
    /// on its own.
    /// </summary>
    public static class Poly1305
    {
        private const uint LimbMask = 0x3ffffff;

        /// <summary>Key length in bytes.</summary>
        public const int Poly1305KeySize = 32;

        /// <summary>Tag length in bytes.</summary>
        public const int Poly1305TagSize = 16;

        /// <summary>Computes the Poly1305 tag of <paramref name="message"/> under <paramref name="key"/>.</summary>
        /// <param name="key">32 byte one-time key.</param>
        /// <param name="message">Message to authenticate.</param>
        /// <returns>The 16 byte tag.</returns>
        /// <exception cref="ArgumentException">The key is not 32 bytes.</exception>
        public static byte[] Compute(ReadOnlySpan<byte> key, ReadOnlySpan<byte> message)
        {
            byte[] tag = new byte[Poly1305TagSize];
            Compute(key, message, tag);
            return tag;
        }

        /// <summary>Computes the Poly1305 tag and writes it into <paramref name="tag"/>.</summary>
        /// <param name="key">32 byte one-time key.</param>
        /// <param name="message">Message to authenticate.</param>
        /// <param name="tag">Receives the 16 byte tag; must hold at least 16 bytes.</param>
        /// <exception cref="ArgumentException">A length is wrong.</exception>
        public static void Compute(ReadOnlySpan<byte> key, ReadOnlySpan<byte> message, Span<byte> tag)
        {
            if (key.Length != Poly1305KeySize)
            {
                throw new ArgumentException("The Poly1305 key must be 32 bytes.", nameof(key));
            }

            if (tag.Length < Poly1305TagSize)
            {
                throw new ArgumentException("The tag buffer must hold at least 16 bytes.", nameof(tag));
            }

            uint t0 = BinaryPrimitives.ReadUInt32LittleEndian(key);
            uint t1 = BinaryPrimitives.ReadUInt32LittleEndian(key.Slice(4));
            uint t2 = BinaryPrimitives.ReadUInt32LittleEndian(key.Slice(8));
            uint t3 = BinaryPrimitives.ReadUInt32LittleEndian(key.Slice(12));

            uint r0 = t0 & 0x3ffffff;
            uint r1 = ((t0 >> 26) | (t1 << 6)) & 0x3ffff03;
            uint r2 = ((t1 >> 20) | (t2 << 12)) & 0x3ffc0ff;
            uint r3 = ((t2 >> 14) | (t3 << 18)) & 0x3f03fff;
            uint r4 = (t3 >> 8) & 0x00fffff;
            uint s1 = r1 * 5;
            uint s2 = r2 * 5;
            uint s3 = r3 * 5;
            uint s4 = r4 * 5;

            uint h0 = 0;
            uint h1 = 0;
            uint h2 = 0;
            uint h3 = 0;
            uint h4 = 0;

            byte[] block = new byte[16];
            int offset = 0;
            while (offset < message.Length)
            {
                int count = Math.Min(16, message.Length - offset);
                Array.Clear(block);
                message.Slice(offset, count).CopyTo(block);
                uint hibit = count == 16 ? 1u << 24 : 0u;

                uint m0 = BinaryPrimitives.ReadUInt32LittleEndian(block);
                uint m1 = BinaryPrimitives.ReadUInt32LittleEndian(block.AsSpan(4));
                uint m2 = BinaryPrimitives.ReadUInt32LittleEndian(block.AsSpan(8));
                uint m3 = BinaryPrimitives.ReadUInt32LittleEndian(block.AsSpan(12));

                h0 += m0 & 0x3ffffff;
                h1 += ((m0 >> 26) | (m1 << 6)) & 0x3ffffff;
                h2 += ((m1 >> 20) | (m2 << 12)) & 0x3ffffff;
                h3 += ((m2 >> 14) | (m3 << 18)) & 0x3ffffff;
                h4 += (m3 >> 8) | hibit;

                ulong d0 = ((ulong)h0 * r0) + ((ulong)h1 * s4) + ((ulong)h2 * s3) + ((ulong)h3 * s2) + ((ulong)h4 * s1);
                ulong d1 = ((ulong)h0 * r1) + ((ulong)h1 * r0) + ((ulong)h2 * s4) + ((ulong)h3 * s3) + ((ulong)h4 * s2);
                ulong carry = d0 >> 26;
                ulong d2 = ((ulong)h0 * r2) + ((ulong)h1 * r1) + ((ulong)h2 * r0) + ((ulong)h3 * s4) + ((ulong)h4 * s3);
                ulong d3 = ((ulong)h0 * r3) + ((ulong)h1 * r2) + ((ulong)h2 * r1) + ((ulong)h3 * r0) + ((ulong)h4 * s4);
                ulong d4 = ((ulong)h0 * r4) + ((ulong)h1 * r3) + ((ulong)h2 * r2) + ((ulong)h3 * r1) + ((ulong)h4 * r0);

                h0 = (uint)d0 & LimbMask;
                d1 += carry;
                carry = d1 >> 26;
                h1 = (uint)d1 & LimbMask;
                d2 += carry;
                carry = d2 >> 26;
                h2 = (uint)d2 & LimbMask;
                d3 += carry;
                carry = d3 >> 26;
                h3 = (uint)d3 & LimbMask;
                d4 += carry;
                carry = d4 >> 26;
                h4 = (uint)d4 & LimbMask;
                h0 += (uint)carry * 5;
                carry = h0 >> 26;
                h0 &= LimbMask;
                h1 += (uint)carry;

                offset += count;
            }

            Array.Clear(block);

            uint c = h1 >> 26;
            h1 &= LimbMask;
            h2 += c;
            c = h2 >> 26;
            h2 &= LimbMask;
            h3 += c;
            c = h3 >> 26;
            h3 &= LimbMask;
            h4 += c;
            c = h4 >> 26;
            h4 &= LimbMask;
            h0 += c * 5;
            c = h0 >> 26;
            h0 &= LimbMask;
            h1 += c;

            uint g0 = h0 + 5;
            c = g0 >> 26;
            g0 &= LimbMask;
            uint g1 = h1 + c;
            c = g1 >> 26;
            g1 &= LimbMask;
            uint g2 = h2 + c;
            c = g2 >> 26;
            g2 &= LimbMask;
            uint g3 = h3 + c;
            c = g3 >> 26;
            g3 &= LimbMask;
            uint g4 = h4 + c - (1u << 26);

            ulong select = (ulong)(g4 >> 31) - 1;
            ulong keep = ~select;
            h0 = (uint)((h0 & keep) | (g0 & select));
            h1 = (uint)((h1 & keep) | (g1 & select));
            h2 = (uint)((h2 & keep) | (g2 & select));
            h3 = (uint)((h3 & keep) | (g3 & select));
            h4 = (uint)((h4 & keep) | (g4 & select));

            ulong f0 = ((ulong)h0 | ((ulong)h1 << 26)) & 0xffffffff;
            ulong f1 = (((ulong)h1 >> 6) | ((ulong)h2 << 20)) & 0xffffffff;
            ulong f2 = (((ulong)h2 >> 12) | ((ulong)h3 << 14)) & 0xffffffff;
            ulong f3 = (((ulong)h3 >> 18) | ((ulong)h4 << 8)) & 0xffffffff;

            f0 += BinaryPrimitives.ReadUInt32LittleEndian(key.Slice(16));
            f1 += BinaryPrimitives.ReadUInt32LittleEndian(key.Slice(20)) + (f0 >> 32);
            f2 += BinaryPrimitives.ReadUInt32LittleEndian(key.Slice(24)) + (f1 >> 32);
            f3 += BinaryPrimitives.ReadUInt32LittleEndian(key.Slice(28)) + (f2 >> 32);

            BinaryPrimitives.WriteUInt32LittleEndian(tag, (uint)f0);
            BinaryPrimitives.WriteUInt32LittleEndian(tag.Slice(4), (uint)f1);
            BinaryPrimitives.WriteUInt32LittleEndian(tag.Slice(8), (uint)f2);
            BinaryPrimitives.WriteUInt32LittleEndian(tag.Slice(12), (uint)f3);
        }
    }
}
