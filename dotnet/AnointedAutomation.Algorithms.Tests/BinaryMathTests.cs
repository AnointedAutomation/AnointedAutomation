// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using AnointedAutomation.Algorithms.Binary;
using Xunit;

namespace AnointedAutomation.Algorithms.Tests
{
    /// <summary>
    /// Unit tests for the binary algorithms: rounding to powers of two and to multiples of an alignment matches the
    /// fork, already-aligned values stay put, and an input that would wrap or cannot name groups is refused.
    /// </summary>
    public class BinaryMathTests
    {

        /// <summary>
        /// Proves that a value already a multiple of the alignment stays as it is, in both directions of the number
        /// line.
        /// </summary>
        [Fact]
        public void AlignDown_AlreadyAligned_ReturnsSame()
        {
            Assert.Equal(16, BinaryMath.AlignDown(16, 8));
            Assert.Equal(-16, BinaryMath.AlignDown(-13, 8));
        }

        /// <summary>
        /// Proves that thirteen rounds down to eight at an alignment of eight, the result the fork's AlignDown gives.
        /// </summary>
        [Fact]
        public void AlignDown_ThirteenByEight_ReturnsEight()
        {
            Assert.Equal(8, BinaryMath.AlignDown(13, 8));
        }

        /// <summary>
        /// Proves that an alignment that is not a power of two is refused, because the fork's bit mask would round to a
        /// number that is not a multiple of it.
        /// </summary>
        [Fact]
        public void Alignment_NotPowerOfTwo_Throws()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => BinaryMath.AlignUp(13, 6));
            Assert.Throws<ArgumentOutOfRangeException>(() => BinaryMath.AlignDown(13, 6));
            Assert.Throws<ArgumentOutOfRangeException>(() => BinaryMath.IsAligned(13, 6));
        }

        /// <summary>
        /// Proves that an alignment of zero or less is refused for every alignment algorithm, because no groups are
        /// named by it.
        /// </summary>
        [Fact]
        public void Alignment_ZeroOrNegative_Throws()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => BinaryMath.AlignUp(13, 0));
            Assert.Throws<ArgumentOutOfRangeException>(() => BinaryMath.AlignDown(13, -8));
            Assert.Throws<ArgumentOutOfRangeException>(() => BinaryMath.IsAligned(13, 0));
        }

        /// <summary>
        /// Proves that a value already a multiple of the alignment stays as it is, and that a negative value rounds up
        /// toward zero, as the fork's bit mask does.
        /// </summary>
        [Fact]
        public void AlignUp_AlreadyAlignedAndNegative_MatchesTheFork()
        {
            Assert.Equal(16, BinaryMath.AlignUp(16, 8));
            Assert.Equal(-8, BinaryMath.AlignUp(-13, 8));
        }

        /// <summary>
        /// Proves that an alignment that would push the result past the int range is refused instead of wrapping.
        /// </summary>
        [Fact]
        public void AlignUp_Overflow_Throws()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => BinaryMath.AlignUp(int.MaxValue, 8));
        }

        /// <summary>
        /// Proves that thirteen rounds up to sixteen at an alignment of eight, the result the fork's AlignUp gives.
        /// </summary>
        [Fact]
        public void AlignUp_ThirteenByEight_ReturnsSixteen()
        {
            Assert.Equal(16, BinaryMath.AlignUp(13, 8));
        }

        /// <summary>
        /// Proves that a multiple of the alignment is reported as aligned, the result the fork's IsAligned gives.
        /// </summary>
        [Fact]
        public void IsAligned_Multiple_ReturnsTrue()
        {
            Assert.True(BinaryMath.IsAligned(16, 8));
            Assert.True(BinaryMath.IsAligned(0, 8));
        }

        /// <summary>
        /// Proves that a value between two multiples is reported as not aligned, so the check tells both cases.
        /// </summary>
        [Fact]
        public void IsAligned_Otherwise_ReturnsFalse()
        {
            Assert.False(BinaryMath.IsAligned(13, 8));
        }

        /// <summary>
        /// Proves that a value already a power of two stays as it is, so rounding up is stable when it runs twice.
        /// </summary>
        [Fact]
        public void NextPowerOfTwo_AlreadyPowerOfTwo_ReturnsSame()
        {
            Assert.Equal(1, BinaryMath.NextPowerOfTwo(1));
            Assert.Equal(8, BinaryMath.NextPowerOfTwo(8));
        }
        /// <summary>
        /// Proves that five rounds up to eight, the result the fork's NextPowerOfTwo(int) gives.
        /// </summary>
        [Fact]
        public void NextPowerOfTwo_Five_ReturnsEight()
        {
            Assert.Equal(8, BinaryMath.NextPowerOfTwo(5));
        }

        /// <summary>
        /// Proves that a negative value is refused, because no power of two is negative.
        /// </summary>
        [Fact]
        public void NextPowerOfTwo_Negative_Throws()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => BinaryMath.NextPowerOfTwo(-1));
        }

        /// <summary>
        /// Proves that a value whose next power of two does not fit an int is refused instead of wrapping, which the
        /// fork's shift does above 1 &lt;&lt; 30.
        /// </summary>
        [Fact]
        public void NextPowerOfTwo_TooLarge_Throws()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => BinaryMath.NextPowerOfTwo(1073741825));
            Assert.Throws<ArgumentOutOfRangeException>(() => BinaryMath.NextPowerOfTwo(int.MaxValue));
        }

        /// <summary>
        /// Proves that zero stays zero, which is the answer the fork gives for a buffer of no size.
        /// </summary>
        [Fact]
        public void NextPowerOfTwo_Zero_ReturnsZero()
        {
            Assert.Equal(0, BinaryMath.NextPowerOfTwo(0));
        }

        /// <summary>
        /// Proves that a value already a power of two stays as it is, so rounding down is stable when it runs twice.
        /// </summary>
        [Fact]
        public void PreviousPowerOfTwo_AlreadyPowerOfTwo_ReturnsSame()
        {
            Assert.Equal(1, BinaryMath.PreviousPowerOfTwo(1));
            Assert.Equal(8, BinaryMath.PreviousPowerOfTwo(8));
        }

        /// <summary>
        /// Proves that ten rounds down to eight, the result the fork's PreviousPowerOfTwo(int) gives.
        /// </summary>
        [Fact]
        public void PreviousPowerOfTwo_Ten_ReturnsEight()
        {
            Assert.Equal(8, BinaryMath.PreviousPowerOfTwo(10));
        }

        /// <summary>
        /// Proves that zero and negative values are refused, because the fork's logarithm of them has no power of two.
        /// </summary>
        [Fact]
        public void PreviousPowerOfTwo_ZeroOrNegative_Throws()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => BinaryMath.PreviousPowerOfTwo(0));
            Assert.Throws<ArgumentOutOfRangeException>(() => BinaryMath.PreviousPowerOfTwo(-8));
        }
    }
}
