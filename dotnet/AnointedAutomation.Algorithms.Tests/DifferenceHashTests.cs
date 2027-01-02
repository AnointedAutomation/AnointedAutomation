// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using AnointedAutomation.Algorithms.Hashing;
using Xunit;

namespace AnointedAutomation.Algorithms.Tests
{
    /// <summary>
    /// Unit tests for the 64-bit difference hash: each comparison sets one bit, and invalid input is refused.
    /// </summary>
    public class DifferenceHashTests
    {
        private const string Grayscale9x8 = "grayscale9x8";
        /// <summary>
        /// Proves that the algorithm is listed in the catalog as in-process only, so the command-line tool does not
        /// offer a byte array and ulong that cannot cross a command line.
        /// </summary>
        [Fact]
        public void Catalog_ListsDifferenceHash()
        {
            AlgorithmInfo? info;
            Assert.True(AlgorithmCatalog.TryFind("difference-hash-64", out info));
            Assert.NotNull(info);
            Assert.True(info.inProcessOnly);
        }

        /// <summary>
        /// Proves that a flat image sets no bit, because no pixel is greater than its right neighbour: all 100 => 0.
        /// </summary>
        [Fact]
        public void DifferenceHash64_AllBytesEqual_ReturnsZero()
        {
            byte[] image = new byte[72];
            for (int i = 0; i < image.Length; i++)
            {
                image[i] = 100;
            }

            Assert.Equal(0UL, DifferenceHash.DifferenceHash64(image));
        }

        /// <summary>
        /// Proves that every ascending row sets no bit, because no pixel is greater than its right neighbour: every
        /// row 1..9 => 0.
        /// </summary>
        [Fact]
        public void DifferenceHash64_EveryRowAscending_ReturnsZero()
        {
            byte[] image = new byte[72];
            for (int row = 0; row < 8; row++)
            {
                for (int column = 0; column < 9; column++)
                {
                    image[row * 9 + column] = (byte)(column + 1);
                }
            }

            Assert.Equal(0UL, DifferenceHash.DifferenceHash64(image));
        }

        /// <summary>
        /// Proves that every descending row sets all 64 bits, because each of the 64 comparisons is greater: every
        /// row 9..1 => 0xFFFFFFFFFFFFFFFF.
        /// </summary>
        [Fact]
        public void DifferenceHash64_EveryRowDescending_ReturnsAllOnes()
        {
            byte[] image = new byte[72];
            for (int row = 0; row < 8; row++)
            {
                for (int column = 0; column < 9; column++)
                {
                    image[row * 9 + column] = (byte)(9 - column);
                }
            }

            Assert.Equal(0xFFFFFFFFFFFFFFFFUL, DifferenceHash.DifferenceHash64(image));
        }

        /// <summary>
        /// Proves that only row 0 descending sets the low byte, because row 0 owns bits 0..7: row 0 9..1 with other
        /// rows constant => 0xFF.
        /// </summary>
        [Fact]
        public void DifferenceHash64_FirstRowDescending_ReturnsLowByte()
        {
            byte[] image = new byte[72];
            for (int row = 0; row < 8; row++)
            {
                for (int column = 0; column < 9; column++)
                {
                    image[row * 9 + column] = row == 0 ? (byte)(9 - column) : (byte)100;
                }
            }

            Assert.Equal(0xFFUL, DifferenceHash.DifferenceHash64(image));
        }

        /// <summary>
        /// Proves that a 71-byte image is refused with ArgumentException, because one byte short is not 8 rows of 9.
        /// </summary>
        [Fact]
        public void DifferenceHash64_Length71_ThrowsArgumentException()
        {
            ArgumentException error = Assert.Throws<ArgumentException>(
                () => DifferenceHash.DifferenceHash64(new byte[71]));

            Assert.Equal(Grayscale9x8, error.ParamName);
        }

        /// <summary>
        /// Proves that a 73-byte image is refused with ArgumentException, because one byte over is not 8 rows of 9.
        /// </summary>
        [Fact]
        public void DifferenceHash64_Length73_ThrowsArgumentException()
        {
            ArgumentException error = Assert.Throws<ArgumentException>(
                () => DifferenceHash.DifferenceHash64(new byte[73]));

            Assert.Equal(Grayscale9x8, error.ParamName);
        }

        /// <summary>
        /// Proves that a null image is refused with ArgumentNullException instead of reading its length.
        /// </summary>
        [Fact]
        public void DifferenceHash64_Null_ThrowsArgumentNullException()
        {
            ArgumentNullException error = Assert.Throws<ArgumentNullException>(
                () => DifferenceHash.DifferenceHash64(null!));

            Assert.Equal(Grayscale9x8, error.ParamName);
        }
    }
}
