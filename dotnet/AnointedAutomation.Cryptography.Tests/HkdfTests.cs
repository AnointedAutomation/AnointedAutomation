// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using Xunit;

namespace AnointedAutomation.Cryptography.Tests
{
    /// <summary>
    /// Proves HKDF-SHA256 against the three test cases of RFC 5869 appendix A.
    /// </summary>
    public class HkdfTests
    {
        /// <summary>
        /// Proves RFC 5869 appendix A.1, which uses a non-empty salt and info.
        /// </summary>
        [Fact]
        public void DeriveSha256_Rfc5869CaseA1_ReturnsExpectedOutput()
        {
            // Arrange
            byte[] ikm = TestVectors.FromHex("0b0b0b0b0b0b0b0b0b0b0b0b0b0b0b0b0b0b0b0b0b0b");
            byte[] salt = TestVectors.FromHex("000102030405060708090a0b0c");
            byte[] info = TestVectors.FromHex("f0f1f2f3f4f5f6f7f8f9");
            byte[] expected = TestVectors.FromHex("3cb25f25faacd57a90434f64d0362f2a2d2d0a90cf1a5a4c5db02d56ecc4c5bf34007208d5b887185865");
            byte[] actual = new byte[42];

            // Act
            Hkdf.DeriveSha256(ikm, salt, info, actual);

            // Assert
            Assert.Equal(expected, actual);
        }

        /// <summary>
        /// Proves RFC 5869 appendix A.2, the long input case with an 80 byte salt, info and output.
        /// </summary>
        [Fact]
        public void DeriveSha256_Rfc5869CaseA2LongInputs_ReturnsExpectedOutput()
        {
            // Arrange
            byte[] ikm = TestVectors.FromHex("000102030405060708090a0b0c0d0e0f101112131415161718191a1b1c1d1e1f202122232425262728292a2b2c2d2e2f303132333435363738393a3b3c3d3e3f404142434445464748494a4b4c4d4e4f");
            byte[] salt = TestVectors.FromHex("606162636465666768696a6b6c6d6e6f707172737475767778797a7b7c7d7e7f808182838485868788898a8b8c8d8e8f909192939495969798999a9b9c9d9e9fa0a1a2a3a4a5a6a7a8a9aaabacadaeaf");
            byte[] info = TestVectors.FromHex("b0b1b2b3b4b5b6b7b8b9babbbcbdbebfc0c1c2c3c4c5c6c7c8c9cacbcccdcecfd0d1d2d3d4d5d6d7d8d9dadbdcdddedfe0e1e2e3e4e5e6e7e8e9eaebecedeeeff0f1f2f3f4f5f6f7f8f9fafbfcfdfeff");
            byte[] expected = TestVectors.FromHex("b11e398dc80327a1c8e7f78c596a49344f012eda2d4efad8a050cc4c19afa97c59045a99cac7827271cb41c65e590e09da3275600c2f09b8367793a9aca3db71cc30c58179ec3e87c14c01d5c1f3434f1d87");
            byte[] actual = new byte[82];

            // Act
            Hkdf.DeriveSha256(ikm, salt, info, actual);

            // Assert
            Assert.Equal(expected, actual);
        }

        /// <summary>
        /// Proves RFC 5869 appendix A.3, which uses the empty salt and empty info.
        /// </summary>
        [Fact]
        public void DeriveSha256_Rfc5869CaseA3_ReturnsExpectedOutput()
        {
            // Arrange
            byte[] ikm = TestVectors.FromHex("0b0b0b0b0b0b0b0b0b0b0b0b0b0b0b0b0b0b0b0b0b0b");
            byte[] expected = TestVectors.FromHex("8da4e775a563c18f715f802a063c5a31b8a11f5c5ee1879ec3454e5f3c738d2d9d201395faa4b61a96c8");
            byte[] actual = new byte[42];

            // Act
            Hkdf.DeriveSha256(ikm, ReadOnlySpan<byte>.Empty, ReadOnlySpan<byte>.Empty, actual);

            // Assert
            Assert.Equal(expected, actual);
        }

        /// <summary>
        /// Proves that an output longer than 255 hash lengths is rejected instead of wrapping the counter.
        /// </summary>
        [Fact]
        public void DeriveSha256_OutputTooLong_ThrowsArgumentException()
        {
            // Arrange
            byte[] ikm = new byte[16];
            byte[] output = new byte[(255 * 32) + 1];

            // Act
            Action derive = () => Hkdf.DeriveSha256(ikm, ReadOnlySpan<byte>.Empty, ReadOnlySpan<byte>.Empty, output);

            // Assert
            Assert.Throws<ArgumentException>(derive);
        }
    }
}
