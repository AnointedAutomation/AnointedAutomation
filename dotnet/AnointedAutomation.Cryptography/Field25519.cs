// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Buffers.Binary;
using System.Security.Cryptography;

namespace AnointedAutomation.Cryptography
{
    /// <summary>
    /// One element of the field GF(2^255 - 19), held as five 51-bit limbs. Every operation here is branch free on the
    /// element's value, so the same instruction sequence runs for any field element.
    /// </summary>
    internal struct FieldElement
    {
        internal ulong L0;
        internal ulong L1;
        internal ulong L2;
        internal ulong L3;
        internal ulong L4;
    }

    /// <summary>
    /// Arithmetic in GF(2^255 - 19) with radix 2^51 limbs and <see cref="UInt128"/> products. The final reduction and
    /// the conditional swap are constant time; nothing here branches on a limb value.
    /// </summary>
    internal static unsafe class Field25519
    {
        /// <summary>
        /// The length, in bytes, of a canonical field element encoding.
        /// </summary>
        internal const int Length = 32;

        private const ulong LimbMask = 2251799813685247UL;

        private static readonly byte[] CanonicalLimit =
        {
            0xed, 0xff, 0xff, 0xff, 0xff, 0xff, 0xff, 0xff,
            0xff, 0xff, 0xff, 0xff, 0xff, 0xff, 0xff, 0xff,
            0xff, 0xff, 0xff, 0xff, 0xff, 0xff, 0xff, 0xff,
            0xff, 0xff, 0xff, 0xff, 0xff, 0xff, 0xff, 0x7f,
        };

        /// <summary>
        /// Writes the additive identity.
        /// </summary>
        /// <param name="r">The element to set.</param>
        [SecretDependent]
        internal static void Zero(out FieldElement r)
        {
            r = default;
        }

        /// <summary>
        /// Writes the multiplicative identity.
        /// </summary>
        /// <param name="r">The element to set.</param>
        [SecretDependent]
        internal static void One(out FieldElement r)
        {
            r = default;
            r.L0 = 1;
        }

        /// <summary>
        /// Adds two field elements.
        /// </summary>
        /// <param name="r">The sum.</param>
        /// <param name="a">The first addend.</param>
        /// <param name="b">The second addend.</param>
        [SecretDependent]
        internal static void Add(out FieldElement r, in FieldElement a, in FieldElement b)
        {
            FieldElement t = default;
            t.L0 = a.L0 + b.L0;
            t.L1 = a.L1 + b.L1;
            t.L2 = a.L2 + b.L2;
            t.L3 = a.L3 + b.L3;
            t.L4 = a.L4 + b.L4;
            Carry(out r, t);
        }

        /// <summary>
        /// Subtracts one field element from another.
        /// </summary>
        /// <param name="r">The difference.</param>
        /// <param name="a">The minuend.</param>
        /// <param name="b">The subtrahend.</param>
        [SecretDependent]
        internal static void Sub(out FieldElement r, in FieldElement a, in FieldElement b)
        {
            FieldElement t = default;
            t.L0 = a.L0 + ((2UL * LimbMask) - 36) - b.L0;
            t.L1 = a.L1 + (2UL * LimbMask) - b.L1;
            t.L2 = a.L2 + (2UL * LimbMask) - b.L2;
            t.L3 = a.L3 + (2UL * LimbMask) - b.L3;
            t.L4 = a.L4 + (2UL * LimbMask) - b.L4;
            Carry(out r, t);
        }

        /// <summary>
        /// Negates a field element.
        /// </summary>
        /// <param name="r">The negation.</param>
        /// <param name="a">The element to negate.</param>
        [SecretDependent]
        internal static void Negate(out FieldElement r, in FieldElement a)
        {
            Zero(out FieldElement zero);
            Sub(out r, zero, a);
        }

        /// <summary>
        /// Multiplies two field elements.
        /// </summary>
        /// <param name="r">The product.</param>
        /// <param name="a">The first factor.</param>
        /// <param name="b">The second factor.</param>
        [SecretDependent]
        internal static void Mul(out FieldElement r, in FieldElement a, in FieldElement b)
        {
            UInt128 t0 = ((UInt128)a.L0 * b.L0)
                + ((UInt128)19 * (((UInt128)a.L1 * b.L4) + ((UInt128)a.L2 * b.L3) + ((UInt128)a.L3 * b.L2) + ((UInt128)a.L4 * b.L1)));
            UInt128 t1 = ((UInt128)a.L0 * b.L1)
                + ((UInt128)a.L1 * b.L0)
                + ((UInt128)19 * (((UInt128)a.L2 * b.L4) + ((UInt128)a.L3 * b.L3) + ((UInt128)a.L4 * b.L2)));
            UInt128 t2 = ((UInt128)a.L0 * b.L2)
                + ((UInt128)a.L1 * b.L1)
                + ((UInt128)a.L2 * b.L0)
                + ((UInt128)19 * (((UInt128)a.L3 * b.L4) + ((UInt128)a.L4 * b.L3)));
            UInt128 t3 = ((UInt128)a.L0 * b.L3)
                + ((UInt128)a.L1 * b.L2)
                + ((UInt128)a.L2 * b.L1)
                + ((UInt128)a.L3 * b.L0)
                + ((UInt128)19 * ((UInt128)a.L4 * b.L4));
            UInt128 t4 = ((UInt128)a.L0 * b.L4)
                + ((UInt128)a.L1 * b.L3)
                + ((UInt128)a.L2 * b.L2)
                + ((UInt128)a.L3 * b.L1)
                + ((UInt128)a.L4 * b.L0);

            ulong l0 = (ulong)t0 & LimbMask;
            ulong c = (ulong)(t0 >> 51);
            t1 += c;
            ulong l1 = (ulong)t1 & LimbMask;
            c = (ulong)(t1 >> 51);
            t2 += c;
            ulong l2 = (ulong)t2 & LimbMask;
            c = (ulong)(t2 >> 51);
            t3 += c;
            ulong l3 = (ulong)t3 & LimbMask;
            c = (ulong)(t3 >> 51);
            t4 += c;
            ulong l4 = (ulong)t4 & LimbMask;
            c = (ulong)(t4 >> 51);

            l0 += c * 19;
            c = l0 >> 51;
            l0 &= LimbMask;
            l1 += c;
            c = l1 >> 51;
            l1 &= LimbMask;
            l2 += c;
            c = l2 >> 51;
            l2 &= LimbMask;
            l3 += c;
            c = l3 >> 51;
            l3 &= LimbMask;
            l4 += c;
            c = l4 >> 51;
            l4 &= LimbMask;
            l0 += c * 19;
            c = l0 >> 51;
            l0 &= LimbMask;
            l1 += c;

            r = default;
            r.L0 = l0;
            r.L1 = l1;
            r.L2 = l2;
            r.L3 = l3;
            r.L4 = l4;
        }

        /// <summary>
        /// Squares a field element.
        /// </summary>
        /// <param name="r">The square.</param>
        /// <param name="a">The element to square.</param>
        [SecretDependent]
        internal static void Square(out FieldElement r, in FieldElement a)
        {
            Mul(out r, a, a);
        }

        /// <summary>
        /// Multiplies a field element by a small unsigned integer.
        /// </summary>
        /// <param name="r">The product.</param>
        /// <param name="a">The field element.</param>
        /// <param name="factor">The small factor, at most 2^20.</param>
        [SecretDependent]
        internal static void MulSmall(out FieldElement r, in FieldElement a, ulong factor)
        {
            UInt128 t0 = (UInt128)a.L0 * factor;
            UInt128 t1 = (UInt128)a.L1 * factor;
            UInt128 t2 = (UInt128)a.L2 * factor;
            UInt128 t3 = (UInt128)a.L3 * factor;
            UInt128 t4 = (UInt128)a.L4 * factor;

            ulong l0 = (ulong)t0 & LimbMask;
            ulong c = (ulong)(t0 >> 51);
            t1 += c;
            ulong l1 = (ulong)t1 & LimbMask;
            c = (ulong)(t1 >> 51);
            t2 += c;
            ulong l2 = (ulong)t2 & LimbMask;
            c = (ulong)(t2 >> 51);
            t3 += c;
            ulong l3 = (ulong)t3 & LimbMask;
            c = (ulong)(t3 >> 51);
            t4 += c;
            ulong l4 = (ulong)t4 & LimbMask;
            c = (ulong)(t4 >> 51);

            l0 += c * 19;
            c = l0 >> 51;
            l0 &= LimbMask;
            l1 += c;
            c = l1 >> 51;
            l1 &= LimbMask;
            l2 += c;

            r = default;
            r.L0 = l0;
            r.L1 = l1;
            r.L2 = l2;
            r.L3 = l3;
            r.L4 = l4;
        }

        /// <summary>
        /// Conditionally swaps two field elements without branching. When <paramref name="swap"/> is one the elements
        /// trade places; when it is zero they stay as they are.
        /// </summary>
        /// <param name="a">The first element.</param>
        /// <param name="b">The second element.</param>
        /// <param name="swap">One to swap, zero to keep.</param>
        [SecretDependent]
        internal static void ConditionalSwap(ref FieldElement a, ref FieldElement b, ulong swap)
        {
            ulong mask = 0UL - swap;
            ulong t0 = mask & (a.L0 ^ b.L0);
            ulong t1 = mask & (a.L1 ^ b.L1);
            ulong t2 = mask & (a.L2 ^ b.L2);
            ulong t3 = mask & (a.L3 ^ b.L3);
            ulong t4 = mask & (a.L4 ^ b.L4);
            a.L0 ^= t0;
            b.L0 ^= t0;
            a.L1 ^= t1;
            b.L1 ^= t1;
            a.L2 ^= t2;
            b.L2 ^= t2;
            a.L3 ^= t3;
            b.L3 ^= t3;
            a.L4 ^= t4;
            b.L4 ^= t4;
        }

        /// <summary>
        /// Selects one of two field elements without branching. When <paramref name="chooseFirst"/> is one the result
        /// is <paramref name="first"/>; when it is zero the result is <paramref name="second"/>.
        /// </summary>
        /// <param name="r">The selected element.</param>
        /// <param name="first">The element chosen by a one bit.</param>
        /// <param name="second">The element chosen by a zero bit.</param>
        /// <param name="chooseFirst">One or zero.</param>
        [SecretDependent]
        internal static void Select(out FieldElement r, in FieldElement first, in FieldElement second, ulong chooseFirst)
        {
            ulong mask = 0UL - chooseFirst;
            r = default;
            r.L0 = (first.L0 & mask) | (second.L0 & ~mask);
            r.L1 = (first.L1 & mask) | (second.L1 & ~mask);
            r.L2 = (first.L2 & mask) | (second.L2 & ~mask);
            r.L3 = (first.L3 & mask) | (second.L3 & ~mask);
            r.L4 = (first.L4 & mask) | (second.L4 & ~mask);
        }

        /// <summary>
        /// Reads a field element from 32 little-endian bytes. The top bit is ignored, matching the wire encoding.
        /// </summary>
        /// <param name="r">The field element.</param>
        /// <param name="bytes">The 32 byte encoding.</param>
        [SecretDependent]
        internal static void FromBytes(out FieldElement r, ReadOnlySpan<byte> bytes)
        {
            ulong w0 = BinaryPrimitives.ReadUInt64LittleEndian(bytes);
            ulong w1 = BinaryPrimitives.ReadUInt64LittleEndian(bytes.Slice(8));
            ulong w2 = BinaryPrimitives.ReadUInt64LittleEndian(bytes.Slice(16));
            ulong w3 = BinaryPrimitives.ReadUInt64LittleEndian(bytes.Slice(24));

            r = default;
            r.L0 = w0 & LimbMask;
            r.L1 = ((w0 >> 51) | (w1 << 13)) & LimbMask;
            r.L2 = ((w1 >> 38) | (w2 << 26)) & LimbMask;
            r.L3 = ((w2 >> 25) | (w3 << 39)) & LimbMask;
            r.L4 = (w3 >> 12) & LimbMask;
        }

        /// <summary>
        /// Writes the canonical 32 byte little-endian encoding of a field element, reduced into 0 to 2^255 - 19.
        /// </summary>
        /// <param name="a">The field element.</param>
        /// <param name="bytes">The destination, 32 bytes long.</param>
        [SecretDependent]
        internal static void ToBytes(in FieldElement a, Span<byte> bytes)
        {
            Carry(out FieldElement t, a);
            Carry(out t, t);
            Carry(out t, t);
            ulong q = (t.L0 + 19) >> 51;
            q = (t.L1 + q) >> 51;
            q = (t.L2 + q) >> 51;
            q = (t.L3 + q) >> 51;
            q = (t.L4 + q) >> 51;

            ulong l0 = t.L0 + (19 * q);
            ulong c = l0 >> 51;
            l0 &= LimbMask;
            ulong l1 = t.L1 + c;
            c = l1 >> 51;
            l1 &= LimbMask;
            ulong l2 = t.L2 + c;
            c = l2 >> 51;
            l2 &= LimbMask;
            ulong l3 = t.L3 + c;
            c = l3 >> 51;
            l3 &= LimbMask;
            ulong l4 = (t.L4 + c) & LimbMask;

            ulong w0 = l0 | (l1 << 51);
            ulong w1 = (l1 >> 13) | (l2 << 38);
            ulong w2 = (l2 >> 26) | (l3 << 25);
            ulong w3 = (l3 >> 39) | (l4 << 12);
            BinaryPrimitives.WriteUInt64LittleEndian(bytes, w0);
            BinaryPrimitives.WriteUInt64LittleEndian(bytes.Slice(8), w1);
            BinaryPrimitives.WriteUInt64LittleEndian(bytes.Slice(16), w2);
            BinaryPrimitives.WriteUInt64LittleEndian(bytes.Slice(24), w3);
        }

        /// <summary>
        /// Compares two field elements in constant time through their canonical encodings.
        /// </summary>
        /// <param name="a">The first element.</param>
        /// <param name="b">The second element.</param>
        /// <returns>True when the elements are equal.</returns>
        internal static bool Equal(in FieldElement a, in FieldElement b)
        {
            Span<byte> left = stackalloc byte[Length];
            Span<byte> right = stackalloc byte[Length];
            ToBytes(in a, left);
            ToBytes(in b, right);
            return CryptographicOperations.FixedTimeEquals(left, right);
        }

        /// <summary>
        /// Tells whether 32 bytes are a canonical field encoding, meaning the masked value is below 2^255 - 19.
        /// </summary>
        /// <param name="bytes">The candidate encoding.</param>
        /// <returns>True when the value is canonical.</returns>
        internal static bool IsCanonical(ReadOnlySpan<byte> bytes)
        {
            if (bytes.Length != Length)
            {
                return false;
            }

            for (int index = Length - 1; index >= 0; index--)
            {
                byte value = bytes[index];
                if (index == Length - 1)
                {
                    value = (byte)(value & 0x7f);
                }

                if (value < CanonicalLimit[index])
                {
                    return true;
                }

                if (value > CanonicalLimit[index])
                {
                    return false;
                }
            }

            return false;
        }

        /// <summary>
        /// Inverts a field element through the fixed exponent p - 2. The exponent is public, and each step selects the
        /// multiply operand with a mask so no branch depends on the element.
        /// </summary>
        /// <param name="r">The inverse.</param>
        /// <param name="a">The element to invert.</param>
        [SecretDependent]
        internal static void Invert(out FieldElement r, in FieldElement a)
        {
            One(out FieldElement one);
            FieldElement accumulator = one;
            for (int bit = 254; bit >= 0; bit--)
            {
                Square(out accumulator, accumulator);
                ulong choose = (InverseExponent[bit >> 6] >> (bit & 63)) & 1UL;
                Select(out FieldElement factor, a, one, choose);
                Mul(out accumulator, accumulator, factor);
            }

            r = accumulator;
        }

        /// <summary>
        /// Raises a field element to the fixed exponent (p + 3) / 8, the exponent that recovers a square root when one
        /// exists. Every step is a square plus a masked multiply, so the exponent path never branches.
        /// </summary>
        /// <param name="r">The result.</param>
        /// <param name="a">The element to raise.</param>
        [SecretDependent]
        internal static void PowSqrtExponent(out FieldElement r, in FieldElement a)
        {
            One(out FieldElement one);
            FieldElement accumulator = one;
            for (int bit = 251; bit >= 0; bit--)
            {
                Square(out accumulator, accumulator);
                ulong choose = (SqrtExponent[bit >> 6] >> (bit & 63)) & 1UL;
                Select(out FieldElement factor, a, one, choose);
                Mul(out accumulator, accumulator, factor);
            }

            r = accumulator;
        }

        private static readonly ulong[] InverseExponent =
        {
            0xffffffffffffffebUL,
            0xffffffffffffffffUL,
            0xffffffffffffffffUL,
            0x7fffffffffffffffUL,
        };

        private static readonly ulong[] SqrtExponent =
        {
            0xfffffffffffffffeUL,
            0xffffffffffffffffUL,
            0xffffffffffffffffUL,
            0x0fffffffffffffffUL,
        };

        [SecretDependent]
        private static void Carry(out FieldElement r, in FieldElement a)
        {
            ulong l0 = a.L0;
            ulong l1 = a.L1;
            ulong l2 = a.L2;
            ulong l3 = a.L3;
            ulong l4 = a.L4;

            for (int pass = 0; pass < 3; pass++)
            {
                ulong c = l0 >> 51;
                l0 &= LimbMask;
                l1 += c;
                c = l1 >> 51;
                l1 &= LimbMask;
                l2 += c;
                c = l2 >> 51;
                l2 &= LimbMask;
                l3 += c;
                c = l3 >> 51;
                l3 &= LimbMask;
                l4 += c;
                c = l4 >> 51;
                l4 &= LimbMask;
                l0 += c * 19;
            }

            r = default;
            r.L0 = l0;
            r.L1 = l1;
            r.L2 = l2;
            r.L3 = l3;
            r.L4 = l4;
        }
    }
}
