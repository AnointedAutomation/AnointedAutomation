// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Buffers.Binary;

namespace AnointedAutomation.Cryptography
{
    /// <summary>
    /// Arithmetic in the prime field of 2^255 - 19 shared by <see cref="X25519"/> and <see cref="Ed25519"/>.
    /// Values are five 51 bit limbs in little endian order, so every schoolbook product fits in a 128 bit integer.
    /// Limb operations never branch on the values, which keeps secret dependent work on one path.
    /// </summary>
    internal struct Field25519
    {
        /// <summary>Mask for one 51 bit limb.</summary>
        internal const ulong LimbMask = (1UL << 51) - 1;

        /// <summary>Least significant limb.</summary>
        internal ulong V0;

        /// <summary>Second limb.</summary>
        internal ulong V1;

        /// <summary>Third limb.</summary>
        internal ulong V2;

        /// <summary>Fourth limb.</summary>
        internal ulong V3;

        /// <summary>Most significant limb.</summary>
        internal ulong V4;

        /// <summary>The additive identity.</summary>
        internal static Field25519 Zero
        {
            get { return default(Field25519); }
        }

        /// <summary>The multiplicative identity.</summary>
        internal static Field25519 One
        {
            get { return new Field25519 { V0 = 1 }; }
        }

        /// <summary>Wraps a small integer.</summary>
        /// <param name="value">Value below 2^51.</param>
        /// <returns>The field element.</returns>
        internal static Field25519 FromUInt64(ulong value)
        {
            return new Field25519 { V0 = value };
        }

        /// <summary>Reads 32 little endian bytes, dropping bit 255 as RFC 7748 section 5 requires.</summary>
        /// <param name="source">Little endian encoding.</param>
        /// <returns>The field element.</returns>
        internal static Field25519 FromBytes(ReadOnlySpan<byte> source)
        {
            ulong b0 = BinaryPrimitives.ReadUInt64LittleEndian(source);
            ulong b1 = BinaryPrimitives.ReadUInt64LittleEndian(source.Slice(8));
            ulong b2 = BinaryPrimitives.ReadUInt64LittleEndian(source.Slice(16));
            ulong b3 = BinaryPrimitives.ReadUInt64LittleEndian(source.Slice(24));
            return new Field25519
            {
                V0 = b0 & LimbMask,
                V1 = ((b0 >> 51) | (b1 << 13)) & LimbMask,
                V2 = ((b1 >> 38) | (b2 << 26)) & LimbMask,
                V3 = ((b2 >> 25) | (b3 << 39)) & LimbMask,
                V4 = (b3 >> 12) & LimbMask
            };
        }

        /// <summary>Writes the fully reduced value as 32 little endian bytes.</summary>
        /// <param name="destination">Receives 32 bytes.</param>
        internal readonly void ToBytes(Span<byte> destination)
        {
            ulong h0 = V0;
            ulong h1 = V1;
            ulong h2 = V2;
            ulong h3 = V3;
            ulong h4 = V4;

            // Limbs grow above 51 bits after an addition or a subtraction, and a carry out of the top limb means the
            // value reached 2^255, which folds back in as 19. Two passes leave every limb below 2^51.
            FoldCarries(ref h0, ref h1, ref h2, ref h3, ref h4);
            FoldCarries(ref h0, ref h1, ref h2, ref h3, ref h4);

            ulong q = (h0 + 19) >> 51;
            q = (h1 + q) >> 51;
            q = (h2 + q) >> 51;
            q = (h3 + q) >> 51;
            q = (h4 + q) >> 51;
            h0 += 19 * q;

            ulong carry = h0 >> 51;
            h0 &= LimbMask;
            h1 += carry;
            carry = h1 >> 51;
            h1 &= LimbMask;
            h2 += carry;
            carry = h2 >> 51;
            h2 &= LimbMask;
            h3 += carry;
            carry = h3 >> 51;
            h3 &= LimbMask;
            h4 += carry;
            h4 &= LimbMask;

            ulong t0 = h0 | (h1 << 51);
            ulong t1 = (h1 >> 13) | (h2 << 38);
            ulong t2 = (h2 >> 26) | (h3 << 25);
            ulong t3 = (h3 >> 39) | (h4 << 12);

            BinaryPrimitives.WriteUInt64LittleEndian(destination, t0);
            BinaryPrimitives.WriteUInt64LittleEndian(destination.Slice(8), t1);
            BinaryPrimitives.WriteUInt64LittleEndian(destination.Slice(16), t2);
            BinaryPrimitives.WriteUInt64LittleEndian(destination.Slice(24), t3);
        }

        /// <summary>Adds two field elements without reducing.</summary>
        /// <param name="left">First summand.</param>
        /// <param name="right">Second summand.</param>
        /// <returns>The sum, below 2^52 per limb.</returns>
        internal static Field25519 Add(in Field25519 left, in Field25519 right)
        {
            Field25519 sum = new Field25519
            {
                V0 = left.V0 + right.V0,
                V1 = left.V1 + right.V1,
                V2 = left.V2 + right.V2,
                V3 = left.V3 + right.V3,
                V4 = left.V4 + right.V4
            };
            return Normalize(sum);
        }

        /// <summary>Subtracts two field elements, adding two times the prime so every limb stays positive.</summary>
        /// <param name="left">Minuend.</param>
        /// <param name="right">Subtrahend.</param>
        /// <returns>The difference modulo 2^255 - 19.</returns>
        internal static Field25519 Sub(in Field25519 left, in Field25519 right)
        {
            // Every limb of the subtrahend is below 2^51 while two times the prime adds at least 2^52 to each limb,
            // so no limb can wrap. The two times prime bias is removed again by the canonical encoding.
            Field25519 difference = new Field25519
            {
                V0 = left.V0 + 0xFFFFFFFFFFFDAUL - right.V0,
                V1 = left.V1 + 0xFFFFFFFFFFFFEUL - right.V1,
                V2 = left.V2 + 0xFFFFFFFFFFFFEUL - right.V2,
                V3 = left.V3 + 0xFFFFFFFFFFFFEUL - right.V3,
                V4 = left.V4 + 0xFFFFFFFFFFFFEUL - right.V4
            };
            return Normalize(difference);
        }

        /// <summary>Negates a field element.</summary>
        /// <param name="value">Value to negate.</param>
        /// <returns>Zero minus the value.</returns>
        internal static Field25519 Neg(in Field25519 value)
        {
            return Sub(Zero, Normalize(value));
        }

        /// <summary>Multiplies two field elements.</summary>
        /// <param name="left">First factor.</param>
        /// <param name="right">Second factor.</param>
        /// <returns>The product modulo 2^255 - 19.</returns>
        internal static Field25519 Mul(in Field25519 left, in Field25519 right)
        {
            UInt128 t0 = ((UInt128)left.V0 * right.V0)
                + ((UInt128)(19 * left.V1) * right.V4)
                + ((UInt128)(19 * left.V2) * right.V3)
                + ((UInt128)(19 * left.V3) * right.V2)
                + ((UInt128)(19 * left.V4) * right.V1);
            UInt128 t1 = ((UInt128)left.V0 * right.V1)
                + ((UInt128)left.V1 * right.V0)
                + ((UInt128)(19 * left.V2) * right.V4)
                + ((UInt128)(19 * left.V3) * right.V3)
                + ((UInt128)(19 * left.V4) * right.V2);
            UInt128 t2 = ((UInt128)left.V0 * right.V2)
                + ((UInt128)left.V1 * right.V1)
                + ((UInt128)left.V2 * right.V0)
                + ((UInt128)(19 * left.V3) * right.V4)
                + ((UInt128)(19 * left.V4) * right.V3);
            UInt128 t3 = ((UInt128)left.V0 * right.V3)
                + ((UInt128)left.V1 * right.V2)
                + ((UInt128)left.V2 * right.V1)
                + ((UInt128)left.V3 * right.V0)
                + ((UInt128)(19 * left.V4) * right.V4);
            UInt128 t4 = ((UInt128)left.V0 * right.V4)
                + ((UInt128)left.V1 * right.V3)
                + ((UInt128)left.V2 * right.V2)
                + ((UInt128)left.V3 * right.V1)
                + ((UInt128)left.V4 * right.V0);

            ulong carry = (ulong)(t0 >> 51);
            t0 &= LimbMask;
            t1 += carry;
            carry = (ulong)(t1 >> 51);
            t1 &= LimbMask;
            t2 += carry;
            carry = (ulong)(t2 >> 51);
            t2 &= LimbMask;
            t3 += carry;
            carry = (ulong)(t3 >> 51);
            t3 &= LimbMask;
            t4 += carry;
            carry = (ulong)(t4 >> 51);
            t4 &= LimbMask;
            t0 += 19 * carry;
            carry = (ulong)(t0 >> 51);
            t0 &= LimbMask;
            t1 += carry;

            Field25519 product = new Field25519
            {
                V0 = (ulong)t0,
                V1 = (ulong)t1,
                V2 = (ulong)t2,
                V3 = (ulong)t3,
                V4 = (ulong)t4
            };
            return Normalize(product);
        }

        /// <summary>Propagates every carry so all five limbs are below 2^51 again.</summary>
        /// <param name="value">Value with limbs below 2^53.</param>
        /// <returns>The same value with every limb below 2^51.</returns>
        internal static Field25519 Normalize(in Field25519 value)
        {
            ulong h0 = value.V0;
            ulong h1 = value.V1;
            ulong h2 = value.V2;
            ulong h3 = value.V3;
            ulong h4 = value.V4;
            FoldCarries(ref h0, ref h1, ref h2, ref h3, ref h4);
            FoldCarries(ref h0, ref h1, ref h2, ref h3, ref h4);
            FoldCarries(ref h0, ref h1, ref h2, ref h3, ref h4);
            return new Field25519
            {
                V0 = h0,
                V1 = h1,
                V2 = h2,
                V3 = h3,
                V4 = h4
            };
        }

        /// <summary>Squares a field element.</summary>
        /// <param name="value">Value to square.</param>
        /// <returns>The square modulo 2^255 - 19.</returns>
        internal static Field25519 Square(in Field25519 value)
        {
            return Mul(value, value);
        }

        /// <summary>Multiplies by the X25519 ladder constant a24 = 121665 from RFC 7748 section 5.</summary>
        /// <param name="value">Value to scale.</param>
        /// <returns>The scaled value modulo 2^255 - 19.</returns>
        internal static Field25519 Mul121665(in Field25519 value)
        {
            UInt128 t0 = (UInt128)value.V0 * 121665;
            UInt128 t1 = ((UInt128)value.V1 * 121665) + (t0 >> 51);
            t0 &= LimbMask;
            UInt128 t2 = ((UInt128)value.V2 * 121665) + (t1 >> 51);
            t1 &= LimbMask;
            UInt128 t3 = ((UInt128)value.V3 * 121665) + (t2 >> 51);
            t2 &= LimbMask;
            UInt128 t4 = ((UInt128)value.V4 * 121665) + (t3 >> 51);
            t3 &= LimbMask;
            ulong carry = (ulong)(t4 >> 51);
            t4 &= LimbMask;
            t0 += 19 * carry;
            ulong overflow = (ulong)(t0 >> 51);
            t0 &= LimbMask;
            t1 += overflow;
            return Normalize(new Field25519
            {
                V0 = (ulong)t0,
                V1 = (ulong)t1,
                V2 = (ulong)t2,
                V3 = (ulong)t3,
                V4 = (ulong)t4
            });
        }

        /// <summary>Raises a field element to a fixed exponent, most significant bit first.</summary>
        /// <param name="value">Base.</param>
        /// <param name="exponent">Little endian exponent bytes.</param>
        /// <returns>The power modulo 2^255 - 19.</returns>
        internal static Field25519 Pow(in Field25519 value, ReadOnlySpan<byte> exponent)
        {
            Field25519 result = One;
            int topBit = (exponent.Length * 8) - 1;
            for (int bit = topBit; bit >= 0; bit--)
            {
                result = Square(result);
                if (((exponent[bit >> 3] >> (bit & 7)) & 1) != 0)
                {
                    result = Mul(result, value);
                }
            }

            return result;
        }

        /// <summary>Computes the multiplicative inverse by raising to 2^255 - 21.</summary>
        /// <param name="value">Value to invert; zero inverts to zero.</param>
        /// <returns>The inverse modulo 2^255 - 19.</returns>
        internal static Field25519 Invert(in Field25519 value)
        {
            return Pow(value, InversionExponent);
        }

        /// <summary>Swaps two field elements without branching on <paramref name="swap"/>.</summary>
        /// <param name="swap">True to exchange the values.</param>
        /// <param name="left">First value.</param>
        /// <param name="right">Second value.</param>
        internal static void ConditionalSwap(bool swap, ref Field25519 left, ref Field25519 right)
        {
            ulong mask = swap ? ulong.MaxValue : 0UL;
            Select(mask, ref left, ref right);
        }

        /// <summary>Copies <paramref name="right"/> into <paramref name="left"/> when the mask is all ones.</summary>
        /// <param name="mask">All ones or all zeros.</param>
        /// <param name="left">Destination.</param>
        /// <param name="right">Source.</param>
        internal static void Select(ulong mask, ref Field25519 left, ref Field25519 right)
        {
            ulong difference = (left.V0 ^ right.V0) & mask;
            left.V0 ^= difference;
            right.V0 ^= difference;
            difference = (left.V1 ^ right.V1) & mask;
            left.V1 ^= difference;
            right.V1 ^= difference;
            difference = (left.V2 ^ right.V2) & mask;
            left.V2 ^= difference;
            right.V2 ^= difference;
            difference = (left.V3 ^ right.V3) & mask;
            left.V3 ^= difference;
            right.V3 ^= difference;
            difference = (left.V4 ^ right.V4) & mask;
            left.V4 ^= difference;
            right.V4 ^= difference;
        }

        /// <summary>Selects one of two field elements without branching.</summary>
        /// <param name="mask">All ones to take <paramref name="whenSet"/>, all zeros to take <paramref name="whenClear"/>.</param>
        /// <param name="whenSet">Value for an all ones mask.</param>
        /// <param name="whenClear">Value for an all zeros mask.</param>
        /// <returns>The selected value.</returns>
        internal static Field25519 Choose(ulong mask, in Field25519 whenSet, in Field25519 whenClear)
        {
            return new Field25519
            {
                V0 = whenClear.V0 ^ ((whenClear.V0 ^ whenSet.V0) & mask),
                V1 = whenClear.V1 ^ ((whenClear.V1 ^ whenSet.V1) & mask),
                V2 = whenClear.V2 ^ ((whenClear.V2 ^ whenSet.V2) & mask),
                V3 = whenClear.V3 ^ ((whenClear.V3 ^ whenSet.V3) & mask),
                V4 = whenClear.V4 ^ ((whenClear.V4 ^ whenSet.V4) & mask)
            };
        }

        private static void FoldCarries(ref ulong h0, ref ulong h1, ref ulong h2, ref ulong h3, ref ulong h4)
        {
            ulong carry = h0 >> 51;
            h0 &= LimbMask;
            h1 += carry;
            carry = h1 >> 51;
            h1 &= LimbMask;
            h2 += carry;
            carry = h2 >> 51;
            h2 &= LimbMask;
            h3 += carry;
            carry = h3 >> 51;
            h3 &= LimbMask;
            h4 += carry;
            carry = h4 >> 51;
            h4 &= LimbMask;
            h0 += 19 * carry;
        }

        /// <summary>Reports whether the value is zero.</summary>
        /// <returns>True when the value is zero modulo the prime.</returns>
        internal readonly bool IsZero()
        {
            Span<byte> encoded = stackalloc byte[32];
            ToBytes(encoded);
            return CryptoBytes.IsZero(encoded);
        }

        /// <summary>Reports the low bit of the canonical encoding, the RFC 8032 sign of x.</summary>
        /// <returns>True when the canonical encoding is odd.</returns>
        internal readonly bool IsNegative()
        {
            Span<byte> encoded = stackalloc byte[32];
            ToBytes(encoded);
            return (encoded[0] & 1) != 0;
        }

        /// <summary>Compares two field elements by their canonical encodings.</summary>
        /// <param name="other">Value to compare against.</param>
        /// <returns>True when both reduce to the same value.</returns>
        internal readonly bool SameValue(in Field25519 other)
        {
            Span<byte> left = stackalloc byte[32];
            Span<byte> right = stackalloc byte[32];
            ToBytes(left);
            other.ToBytes(right);
            return CryptoBytes.FixedTimeEquals(left, right);
        }

        /// <summary>2^255 - 21, the exponent that inverts a field element.</summary>
        private static readonly byte[] InversionExponent = BuildInversionExponent();

        private static byte[] BuildInversionExponent()
        {
            byte[] exponent = new byte[32];
            for (int i = 0; i < exponent.Length; i++)
            {
                exponent[i] = 0xff;
            }

            exponent[0] = 0xeb;
            exponent[31] = 0x7f;
            return exponent;
        }
    }
}
