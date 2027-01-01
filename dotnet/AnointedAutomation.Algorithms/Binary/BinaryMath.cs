// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️


// Derived from Stride via the Anointed fork (https://github.com/AnointedAutomation/stride), MIT License, Copyright (c) .NET Foundation and Contributors, Stride contributors, Silicon Studio Corp.

using System;

namespace AnointedAutomation.Algorithms.Binary
{
    /// <summary>
    /// Whole numbers rounded to a power of two or to a multiple of an alignment, for buffer sizes, texture sizes, bucket
    /// counts, memory alignment, page sizes and batch sizes.
    /// </summary>
    public static class BinaryMath
    {
        /// <summary>The largest power of two an int holds: 1 &lt;&lt; 30.</summary>
        private const int LargestPowerOfTwo = 1 << 30;

        /// <summary>
        /// Rounds a value down to the previous multiple of an alignment, as the fork's
        /// <c>MathUtil.AlignDown(int, int)</c> does, except that a non-power-of-two alignment is refused.
        /// </summary>
        /// <param name="value">The value to align; a multiple of the alignment stays as it is.</param>
        /// <param name="alignment">The alignment: a power of two greater than zero.</param>
        /// <returns>The largest multiple of <paramref name="alignment"/> that is at most <paramref name="value"/>.</returns>
        /// <exception cref="ArgumentOutOfRangeException">The alignment is not a power of two greater than zero.</exception>
        /// <example>A page of thirteen bytes rounded down to eight: <c>AlignDown(13, 8)</c> returns 8.</example>
        [Algorithm(
            "align-down",
            "Round down to a multiple of an alignment: memory alignment, page sizes, batch sizes.",
            "value (int), alignment (int > 0, a power of two)",
            "int, a multiple of alignment at most value",
            "align-down 13 8 => 8",
            "binary-alignment",
            "Intel Corporation. 64 and IA-32 Architectures Optimization Reference Manual, alignment chapter.",
            "Requires a positive power-of-two alignment; negative values follow two's-complement remainder.",
            Evidence.Proven,
            "memory allocator")]
        public static int AlignDown(int value, int alignment)
        {
            int mask = InputGuard.AlignmentMask(alignment);
            return (int)((long)value & ~(long)mask);
        }

        /// <summary>
        /// Rounds a value up to the next multiple of an alignment, as the fork's
        /// <c>MathUtil.AlignUp(int, int)</c> does, except that a non-power-of-two alignment and a result that does not
        /// fit an int are refused.
        /// </summary>
        /// <param name="value">The value to align; a multiple of the alignment stays as it is.</param>
        /// <param name="alignment">The alignment: a power of two greater than zero.</param>
        /// <returns>The smallest multiple of <paramref name="alignment"/> that is at least <paramref name="value"/>.</returns>
        /// <exception cref="ArgumentOutOfRangeException">
        /// The alignment is not a power of two greater than zero, or the aligned value does not fit an int.
        /// </exception>
        /// <example>A page of thirteen bytes rounded to eight: <c>AlignUp(13, 8)</c> returns 16.</example>
        [Algorithm(
            "align-up",
            "Round up to a multiple of an alignment: memory alignment, page sizes, batch sizes.",
            "value (int), alignment (int > 0, a power of two)",
            "int, a multiple of alignment at least value",
            "align-up 13 8 => 16",
            "binary-alignment",
            "Intel Corporation. 64 and IA-32 Architectures Optimization Reference Manual, alignment chapter.",
            "Requires a positive power-of-two alignment; negative values follow two's-complement remainder.",
            Evidence.Proven,
            "memory allocator")]
        public static int AlignUp(int value, int alignment)
        {
            int mask = InputGuard.AlignmentMask(alignment);
            long aligned = ((long)value + mask) & ~(long)mask;
            if (aligned > int.MaxValue || aligned < int.MinValue)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(value),
                    "The value cannot be aligned by " + alignment + " within an int.");
            }

            return (int)aligned;
        }

        /// <summary>
        /// Tells whether a value is a multiple of an alignment, as the fork's <c>MathUtil.IsAligned(int, int)</c> does,
        /// except that a non-power-of-two alignment is refused.
        /// </summary>
        /// <param name="value">The value to check.</param>
        /// <param name="alignment">The alignment: a power of two greater than zero.</param>
        /// <returns>True when <paramref name="value"/> is a multiple of <paramref name="alignment"/>.</returns>
        /// <exception cref="ArgumentOutOfRangeException">The alignment is not a power of two greater than zero.</exception>
        /// <example>A page of sixteen bytes against eight: <c>IsAligned(16, 8)</c> returns true.</example>
        [Algorithm(
            "is-aligned",
            "Check whether a value is a multiple of an alignment: memory alignment, page sizes, batch sizes.",
            "value (int), alignment (int > 0, a power of two)",
            "bool",
            "is-aligned 16 8 => true",
            "binary-alignment",
            "Intel Corporation. 64 and IA-32 Architectures Optimization Reference Manual, alignment chapter.",
            "Requires a positive power-of-two alignment; negative values follow two's-complement remainder.",
            Evidence.Proven,
            "memory allocator")]
        public static bool IsAligned(int value, int alignment)
        {
            int mask = InputGuard.AlignmentMask(alignment);
            return (value & mask) == 0;
        }

        /// <summary>
        /// Rounds a value up to the next power of two, as the fork's <c>MathUtil.NextPowerOfTwo(int)</c> does, except
        /// that a negative value or one too large to round is refused instead of answered with a wrapped number.
        /// </summary>
        /// <param name="value">The value to round; zero stays zero.</param>
        /// <returns>The smallest power of two that is at least <paramref name="value"/>.</returns>
        /// <exception cref="ArgumentOutOfRangeException">
        /// The value is negative, or greater than 1 &lt;&lt; 30, whose next power of two does not fit an int.
        /// </exception>
        /// <example>A buffer of five rounds up: <c>NextPowerOfTwo(5)</c> returns 8.</example>
        [Algorithm(
            "next-power-of-two",
            "Round up to a power of two: buffer sizes, texture sizes, bucket counts.",
            "value (int, 0 to 1073741824)",
            "int, a power of two at least value, or 0 for 0",
            "next-power-of-two 5 => 8",
            "binary-alignment",
            "Intel Corporation. 64 and IA-32 Architectures Optimization Reference Manual, alignment chapter.",
            "Requires a non-negative value; the result can overflow int for large inputs.",
            Evidence.Proven,
            "buffer sizing")]
        public static int NextPowerOfTwo(int value)
        {
            if (value < 0)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(value),
                    "The value must be zero or greater, but it is " + value + ".");
            }

            if (value > LargestPowerOfTwo)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(value),
                    "The value must be at most " + LargestPowerOfTwo + ", because its next power of two does not fit an int.");
            }

            int result = value - 1;
            result |= result >> 1;
            result |= result >> 2;
            result |= result >> 4;
            result |= result >> 8;
            result |= result >> 16;
            return result + 1;
        }

        /// <summary>
        /// Rounds a value down to the previous power of two, as the fork's <c>MathUtil.PreviousPowerOfTwo(int)</c> does,
        /// except that zero and negative values are refused instead of answered by a shift of a bad logarithm.
        /// </summary>
        /// <param name="value">The value to round; a power of two stays as it is.</param>
        /// <returns>The largest power of two that is at most <paramref name="value"/>.</returns>
        /// <exception cref="ArgumentOutOfRangeException">The value is zero or negative.</exception>
        /// <example>A buffer of ten rounds down: <c>PreviousPowerOfTwo(10)</c> returns 8.</example>
        [Algorithm(
            "previous-power-of-two",
            "Round down to a power of two: buffer sizes, texture sizes, bucket counts.",
            "value (int > 0)",
            "int, the largest power of two at most value",
            "previous-power-of-two 10 => 8",
            "binary-alignment",
            "Intel Corporation. 64 and IA-32 Architectures Optimization Reference Manual, alignment chapter.",
            "Requires a positive value; the result is the largest power of two at most the value.",
            Evidence.Proven,
            "buffer sizing")]
        public static int PreviousPowerOfTwo(int value)
        {
            if (value <= 0)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(value),
                    "The value must be greater than zero, but it is " + value + ".");
            }

            int result = 1;
            while (result <= value / 2)
            {
                result <<= 1;
            }

            return result;
        }
    }
}
