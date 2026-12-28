// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Buffers.Binary;

namespace AnointedAutomation.Cryptography
{
    /// <summary>
    /// Arithmetic modulo the order of the Curve25519 base point, L = 2^252 + 27742317777372353535851937790883648493,
    /// with four 64-bit limbs. The long division runs a fixed 512 steps, so the time does not depend on the scalar.
    /// </summary>
    internal static class Scalar25519
    {
        /// <summary>
        /// The length, in bytes, of a reduced scalar.
        /// </summary>
        internal const int Length = Field25519.Length;

        private static readonly ulong[] GroupOrder =
        {
            0x5812631a5cf5d3edUL,
            0x14def9dea2f79cd6UL,
            0x0000000000000000UL,
            0x1000000000000000UL,
        };

        /// <summary>
        /// Tells whether a little-endian scalar is below the group order, without reducing it.
        /// </summary>
        /// <param name="scalar">The 32 byte scalar.</param>
        /// <returns>True when the scalar is canonical.</returns>
        internal static bool IsBelowGroupOrder(ReadOnlySpan<byte> scalar)
        {
            if (scalar.Length != Length)
            {
                return false;
            }

            for (int limb = 3; limb >= 0; limb--)
            {
                ulong value = BinaryPrimitives.ReadUInt64LittleEndian(scalar.Slice(limb * 8));
                if (value < GroupOrder[limb])
                {
                    return true;
                }

                if (value > GroupOrder[limb])
                {
                    return false;
                }
            }

            return false;
        }

        /// <summary>
        /// Computes left times right plus addend, all reduced modulo the group order, and writes the 32 byte result.
        /// </summary>
        /// <param name="left">The 4 limb first factor.</param>
        /// <param name="right">The 4 limb second factor.</param>
        /// <param name="addend">The 4 limb addend.</param>
        /// <param name="result">The destination for the 32 byte reduced sum.</param>
        [SecretDependent]
        internal static void MultiplyAdd(ReadOnlySpan<ulong> left, ReadOnlySpan<ulong> right, ReadOnlySpan<ulong> addend, Span<byte> result)
        {
            Span<byte> bytes = stackalloc byte[64];
            MultiplyWide(left, right, addend, bytes);
            Span<ulong> reduced = stackalloc ulong[4];
            Reduce(bytes, reduced);
            Write(reduced, result);
        }

        /// <summary>
        /// Computes left times right plus addend as a 512-bit little-endian value, without reducing it.
        /// </summary>
        /// <param name="left">The 4 limb first factor.</param>
        /// <param name="right">The 4 limb second factor.</param>
        /// <param name="addend">The 4 limb addend.</param>
        /// <param name="product">The destination for 64 bytes.</param>
        [SecretDependent]
        internal static void MultiplyWide(ReadOnlySpan<ulong> left, ReadOnlySpan<ulong> right, ReadOnlySpan<ulong> addend, Span<byte> product)
        {
            Span<ulong> wide = stackalloc ulong[8];
            wide.Clear();
            for (int i = 0; i < 4; i++)
            {
                UInt128 carry = 0;
                for (int j = 0; j < 4; j++)
                {
                    UInt128 current = ((UInt128)left[i] * right[j]) + wide[i + j] + carry;
                    wide[i + j] = (ulong)current;
                    carry = current >> 64;
                }

                for (int k = i + 4; k < 8; k++)
                {
                    UInt128 current = (UInt128)wide[k] + carry;
                    wide[k] = (ulong)current;
                    carry = current >> 64;
                }
            }

            UInt128 addCarry = 0;
            for (int limb = 0; limb < 4; limb++)
            {
                UInt128 current = (UInt128)wide[limb] + addend[limb] + addCarry;
                wide[limb] = (ulong)current;
                addCarry = current >> 64;
            }

            for (int limb = 4; limb < 8; limb++)
            {
                UInt128 current = (UInt128)wide[limb] + addCarry;
                wide[limb] = (ulong)current;
                addCarry = current >> 64;
            }

            for (int limb = 0; limb < 8; limb++)
            {
                BinaryPrimitives.WriteUInt64LittleEndian(product.Slice(limb * 8), wide[limb]);
            }
        }

        /// <summary>
        /// Reads 32 little-endian bytes into four limbs.
        /// </summary>
        /// <param name="bytes">The 32 byte scalar.</param>
        /// <param name="limbs">The destination for four limbs.</param>
        [SecretDependent]
        internal static void Read(ReadOnlySpan<byte> bytes, Span<ulong> limbs)
        {
            for (int limb = 0; limb < 4; limb++)
            {
                limbs[limb] = BinaryPrimitives.ReadUInt64LittleEndian(bytes.Slice(limb * 8));
            }
        }

        /// <summary>
        /// Reduces a 512-bit little-endian value modulo the group order.
        /// </summary>
        /// <param name="wide">The 64 byte value.</param>
        /// <param name="reduced">The destination for the 4 limb result.</param>
        [SecretDependent]
        internal static void Reduce(ReadOnlySpan<byte> wide, Span<ulong> reduced)
        {
            Span<ulong> remainder = stackalloc ulong[4];
            remainder.Clear();
            for (int bit = 511; bit >= 0; bit--)
            {
                ulong carry = (ulong)((wide[bit >> 3] >> (bit & 7)) & 1);
                for (int limb = 0; limb < 4; limb++)
                {
                    ulong next = remainder[limb] >> 63;
                    remainder[limb] = (remainder[limb] << 1) | carry;
                    carry = next;
                }

                ConditionalSubtract(remainder);
            }

            remainder.CopyTo(reduced);
        }

        /// <summary>
        /// Writes four limbs as 32 little-endian bytes.
        /// </summary>
        /// <param name="limbs">The four limbs.</param>
        /// <param name="bytes">The destination for 32 bytes.</param>
        [SecretDependent]
        internal static void Write(ReadOnlySpan<ulong> limbs, Span<byte> bytes)
        {
            for (int limb = 0; limb < 4; limb++)
            {
                BinaryPrimitives.WriteUInt64LittleEndian(bytes.Slice(limb * 8), limbs[limb]);
            }
        }

        [SecretDependent]
        private static void ConditionalSubtract(Span<ulong> remainder)
        {
            Span<ulong> difference = stackalloc ulong[4];
            ulong borrow = 0;
            for (int limb = 0; limb < 4; limb++)
            {
                UInt128 current = (UInt128)remainder[limb] - GroupOrder[limb] - borrow;
                difference[limb] = (ulong)current;
                borrow = (ulong)(current >> 127);
            }

            ulong mask = 0UL - (1UL - borrow);
            for (int limb = 0; limb < 4; limb++)
            {
                remainder[limb] = (difference[limb] & mask) | (remainder[limb] & ~mask);
            }
        }
    }
}
