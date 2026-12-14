// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Linq;
using Xunit;

namespace AnointedAutomation.Cryptography.Tests
{
    /// <summary>
    /// Proves the blob sealer: key generation, the nonce, ciphertext and tag layout, and every way opening a blob can
    /// fail.
    /// </summary>
    public class BlobCryptoTests
    {
        /// <summary>
        /// Proves that a generated key is 32 random bytes.
        /// </summary>
        [Fact]
        public void GenerateKey_ReturnsThirtyTwoDistinctBytes()
        {
            // Arrange and act
            byte[] first = BlobCrypto.GenerateKey();
            byte[] second = BlobCrypto.GenerateKey();

            // Assert
            Assert.Equal(32, first.Length);
            Assert.Equal(32, second.Length);
            Assert.NotEqual(first, second);
        }

        /// <summary>
        /// Proves that a sealed blob is nonce, ciphertext and tag, and that it opens to the original plaintext with the
        /// same associated data.
        /// </summary>
        [Fact]
        public void SealThenOpen_WithAssociatedData_ReturnsPlaintext()
        {
            // Arrange
            byte[] key = TestVectors.FromHex("000102030405060708090a0b0c0d0e0f101112131415161718191a1b1c1d1e1f");
            byte[] plaintext = TestVectors.FromHex("aabbccddeeff");
            byte[] aad = TestVectors.FromHex("0102");

            // Act
            byte[] sealedBlob = BlobCrypto.Seal(key, plaintext, aad);
            bool opened = BlobCrypto.TryOpen(key, sealedBlob, aad, out byte[] actual);

            // Assert
            Assert.Equal(plaintext.Length + 28, sealedBlob.Length);
            Assert.True(opened);
            Assert.Equal(plaintext, actual);
        }

        /// <summary>
        /// Proves that a changed ciphertext byte, a changed tag byte, a changed nonce byte, different associated data
        /// and a truncated blob all fail to open.
        /// </summary>
        [Fact]
        public void TryOpen_ChangedOrTruncatedInput_ReturnsFalse()
        {
            // Arrange
            byte[] key = TestVectors.FromHex("101112131415161718191a1b1c1d1e1f202122232425262728292a2b2c2d2e2f");
            byte[] sealedBlob = BlobCrypto.Seal(key, TestVectors.FromHex("000102030405"), ReadOnlySpan<byte>.Empty);
            byte[] changedCiphertext = sealedBlob.ToArray();
            changedCiphertext[15] ^= 0x01;
            byte[] changedTag = sealedBlob.ToArray();
            changedTag[changedTag.Length - 1] ^= 0x01;
            byte[] changedNonce = sealedBlob.ToArray();
            changedNonce[0] ^= 0x01;

            // Act
            bool ciphertextEdit = BlobCrypto.TryOpen(key, changedCiphertext, ReadOnlySpan<byte>.Empty, out _);
            bool tagEdit = BlobCrypto.TryOpen(key, changedTag, ReadOnlySpan<byte>.Empty, out _);
            bool nonceEdit = BlobCrypto.TryOpen(key, changedNonce, ReadOnlySpan<byte>.Empty, out _);
            bool wrongAad = BlobCrypto.TryOpen(key, sealedBlob, TestVectors.FromHex("01"), out _);
            bool truncated = BlobCrypto.TryOpen(key, sealedBlob.AsSpan(0, sealedBlob.Length - 1), ReadOnlySpan<byte>.Empty, out _);
            bool shortBlob = BlobCrypto.TryOpen(key, TestVectors.FromHex("00"), ReadOnlySpan<byte>.Empty, out _);

            // Assert
            Assert.False(ciphertextEdit);
            Assert.False(tagEdit);
            Assert.False(nonceEdit);
            Assert.False(wrongAad);
            Assert.False(truncated);
            Assert.False(shortBlob);
        }

        /// <summary>
        /// Proves that a key of the wrong length is rejected by sealing and makes opening return false.
        /// </summary>
        [Fact]
        public void SealAndOpen_WrongKeyLength_ThrowsOrReturnsFalse()
        {
            // Arrange
            byte[] shortKey = new byte[31];
            byte[] blob = BlobCrypto.Seal(TestVectors.FromHex("000102030405060708090a0b0c0d0e0f101112131415161718191a1b1c1d1e1f"), new byte[1], ReadOnlySpan<byte>.Empty);

            // Act
            Action seal = () => BlobCrypto.Seal(shortKey, new byte[1], ReadOnlySpan<byte>.Empty);
            bool opened = BlobCrypto.TryOpen(shortKey, blob, ReadOnlySpan<byte>.Empty, out _);

            // Assert
            Assert.Throws<ArgumentException>(seal);
            Assert.False(opened);
        }

        /// <summary>
        /// Proves the committed blob vector in <c>Own/blob.json</c> byte for byte.
        /// </summary>
        [Fact]
        public void SealWithNonce_OwnBlobVector_MatchesExpectedBytes()
        {
            // Arrange
            OwnVectors.WriteAll();
            using System.Text.Json.JsonDocument document = TestVectors.Load("Own", "blob.json");
            System.Text.Json.JsonElement root = document.RootElement;
            byte[] key = TestVectors.FromHex(root.GetProperty("key").GetString()!);
            byte[] plaintext = TestVectors.FromHex(root.GetProperty("plaintext").GetString()!);
            byte[] aad = TestVectors.FromHex(root.GetProperty("aad").GetString()!);
            byte[] nonce = TestVectors.FromHex(root.GetProperty("nonce").GetString()!);
            byte[] expected = TestVectors.FromHex(root.GetProperty("sealed").GetString()!);

            // Act
            byte[] actual = BlobCrypto.SealWithNonce(key, nonce, plaintext, aad);

            // Assert
            Assert.Equal(expected, actual);
        }
    }
}
