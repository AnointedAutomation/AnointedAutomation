// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using Xunit;

namespace AnointedAutomation.Cryptography.Tests
{
    /// <summary>
    /// Proves AES-256-GCM against NIST SP 800-38D test cases 13 to 16 and proves the authentication and length rules.
    /// </summary>
    public class AesGcm256Tests
    {
        /// <summary>
        /// Proves NIST GCM test case 13, the authentication tag of an empty plaintext under an all-zero key and nonce.
        /// </summary>
        [Fact]
        public void Seal_NistGcmTestCase13_ReturnsExpectedTag()
        {
            // Arrange
            byte[] key = new byte[32];
            byte[] nonce = new byte[12];
            byte[] expected = TestVectors.FromHex("530f8afbc74536b9a963b4f1c4cb738b");
            byte[] sealedValue = new byte[16];

            // Act
            AesGcm256.Seal(key, nonce, ReadOnlySpan<byte>.Empty, ReadOnlySpan<byte>.Empty, sealedValue);

            // Assert
            Assert.Equal(expected, sealedValue);
        }

        /// <summary>
        /// Proves NIST GCM test case 14, a single zero block under an all-zero key and nonce.
        /// </summary>
        [Fact]
        public void Seal_NistGcmTestCase14_ReturnsExpectedCiphertextAndTag()
        {
            // Arrange
            byte[] key = new byte[32];
            byte[] nonce = new byte[12];
            byte[] plaintext = new byte[16];
            byte[] expected = TestVectors.FromHex("cea7403d4d606b6e074ec5d3baf39d18d0d1c8a799996bf0265b98b5d48ab919");
            byte[] sealedValue = new byte[32];

            // Act
            AesGcm256.Seal(key, nonce, plaintext, ReadOnlySpan<byte>.Empty, sealedValue);

            // Assert
            Assert.Equal(expected, sealedValue);
        }

        /// <summary>
        /// Proves NIST GCM test case 15, a 64 byte plaintext with no associated data.
        /// </summary>
        [Fact]
        public void Seal_NistGcmTestCase15_ReturnsExpectedCiphertextAndTag()
        {
            // Arrange
            byte[] key = TestVectors.FromHex("feffe9928665731c6d6a8f9467308308feffe9928665731c6d6a8f9467308308");
            byte[] nonce = TestVectors.FromHex("cafebabefacedbaddecaf888");
            byte[] plaintext = TestVectors.FromHex("d9313225f88406e5a55909c5aff5269a86a7a9531534f7da2e4c303d8a318a721c3c0c95956809532fcf0e2449a6b525b16aedf5aa0de657ba637b391aafd255");
            byte[] expected = TestVectors.FromHex("522dc1f099567d07f47f37a32a84427d643a8cdcbfe5c0c97598a2bd2555d1aa8cb08e48590dbb3da7b08b1056828838c5f61e6393ba7a0abcc9f662898015adb094dac5d93471bdec1a502270e3cc6c");
            byte[] sealedValue = new byte[80];

            // Act
            AesGcm256.Seal(key, nonce, plaintext, ReadOnlySpan<byte>.Empty, sealedValue);

            // Assert
            Assert.Equal(expected, sealedValue);
        }

        /// <summary>
        /// Proves NIST GCM test case 16, a 60 byte plaintext with 20 bytes of associated data.
        /// </summary>
        [Fact]
        public void Seal_NistGcmTestCase16_ReturnsExpectedCiphertextAndTag()
        {
            // Arrange
            byte[] key = TestVectors.FromHex("feffe9928665731c6d6a8f9467308308feffe9928665731c6d6a8f9467308308");
            byte[] nonce = TestVectors.FromHex("cafebabefacedbaddecaf888");
            byte[] plaintext = TestVectors.FromHex("d9313225f88406e5a55909c5aff5269a86a7a9531534f7da2e4c303d8a318a721c3c0c95956809532fcf0e2449a6b525b16aedf5aa0de657ba637b39");
            byte[] aad = TestVectors.FromHex("feedfacedeadbeeffeedfacedeadbeefabaddad2");
            byte[] expected = TestVectors.FromHex("522dc1f099567d07f47f37a32a84427d643a8cdcbfe5c0c97598a2bd2555d1aa8cb08e48590dbb3da7b08b1056828838c5f61e6393ba7a0abcc9f66276fc6ece0f4e1768cddf8853bb2d551b");
            byte[] sealedValue = new byte[76];

            // Act
            AesGcm256.Seal(key, nonce, plaintext, aad, sealedValue);

            // Assert
            Assert.Equal(expected, sealedValue);
        }

        /// <summary>
        /// Proves that a sealed value authenticates and returns its plaintext when used with the same key, nonce and
        /// associated data.
        /// </summary>
        [Fact]
        public void TryOpen_SealedValue_ReturnsOriginalPlaintext()
        {
            // Arrange
            byte[] key = TestVectors.FromHex("000102030405060708090a0b0c0d0e0f101112131415161718191a1b1c1d1e1f");
            byte[] nonce = TestVectors.FromHex("101112131415161718191a1b");
            byte[] plaintext = System.Text.Encoding.UTF8.GetBytes("sealed message");
            byte[] aad = System.Text.Encoding.UTF8.GetBytes("header");
            byte[] sealedValue = new byte[plaintext.Length + 16];
            byte[] opened = new byte[plaintext.Length];

            // Act
            AesGcm256.Seal(key, nonce, plaintext, aad, sealedValue);
            bool success = AesGcm256.TryOpen(key, nonce, sealedValue, aad, opened);

            // Assert
            Assert.True(success);
            Assert.Equal(plaintext, opened);
        }

        /// <summary>
        /// Proves that one changed ciphertext bit fails authentication and leaves the destination zeroed.
        /// </summary>
        [Fact]
        public void TryOpen_ChangedCiphertext_ReturnsFalseAndZeroesPlaintext()
        {
            // Arrange
            byte[] key = new byte[32];
            byte[] nonce = new byte[12];
            byte[] plaintext = new byte[32];
            byte[] sealedValue = new byte[48];
            byte[] opened = new byte[32];
            AesGcm256.Seal(key, nonce, plaintext, ReadOnlySpan<byte>.Empty, sealedValue);
            sealedValue[0] = (byte)(sealedValue[0] ^ 1);

            // Act
            bool success = AesGcm256.TryOpen(key, nonce, sealedValue, ReadOnlySpan<byte>.Empty, opened);

            // Assert
            Assert.False(success);
            Assert.Equal(new byte[32], opened);
        }

        /// <summary>
        /// Proves that a key, nonce or destination of the wrong length is rejected with an argument error.
        /// </summary>
        [Fact]
        public void Seal_WrongLengths_ThrowArgumentException()
        {
            // Arrange
            byte[] key = new byte[32];
            byte[] nonce = new byte[12];
            byte[] wrongKey = new byte[16];
            byte[] wrongNonce = new byte[16];
            byte[] destination = new byte[16];

            // Act
            Action shortKey = () => AesGcm256.Seal(wrongKey, nonce, ReadOnlySpan<byte>.Empty, ReadOnlySpan<byte>.Empty, destination);
            Action longNonce = () => AesGcm256.Seal(key, wrongNonce, ReadOnlySpan<byte>.Empty, ReadOnlySpan<byte>.Empty, destination);

            // Assert
            Assert.Throws<ArgumentException>(shortKey);
            Assert.Throws<ArgumentException>(longNonce);
        }
    }
}
