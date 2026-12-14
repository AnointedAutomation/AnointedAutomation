// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using Xunit;

namespace AnointedAutomation.Cryptography.Tests
{
    /// <summary>
    /// Proves Ed25519 against the RFC 8032 section 7.1 vectors and the strict verification rules: canonical encodings,
    /// S below the group order, no small order points and the cofactorless equation.
    /// </summary>
    public class Ed25519Tests
    {
        private static readonly RfcVector[] Vectors =
        {
            Rfc8032Vectors.Test1,
            Rfc8032Vectors.Test2,
            Rfc8032Vectors.Test3,
            Rfc8032Vectors.Test1024,
            Rfc8032Vectors.TestShaAbc,
        };

        /// <summary>
        /// Proves that each RFC 8032 section 7.1 seed derives the published public key.
        /// </summary>
        /// <param name="index">The index of the vector to check.</param>
        [Theory]
        [InlineData(0)]
        [InlineData(1)]
        [InlineData(2)]
        [InlineData(3)]
        [InlineData(4)]
        public void PublicKeyFromSeed_Rfc8032Vectors_MatchesPublicKey(int index)
        {
            // Arrange
            RfcVector vector = Vectors[index];
            byte[] seed = TestVectors.FromHex(vector.Secret);
            byte[] expected = TestVectors.FromHex(vector.PublicKey);
            byte[] actual = new byte[32];

            // Act
            Ed25519.PublicKeyFromSeed(seed, actual);

            // Assert
            Assert.Equal(expected, actual);
        }

        /// <summary>
        /// Proves that each RFC 8032 section 7.1 seed signs the published message into the published signature.
        /// </summary>
        /// <param name="index">The index of the vector to check.</param>
        [Theory]
        [InlineData(0)]
        [InlineData(1)]
        [InlineData(2)]
        [InlineData(3)]
        [InlineData(4)]
        public void Sign_Rfc8032Vectors_MatchesSignature(int index)
        {
            // Arrange
            RfcVector vector = Vectors[index];
            byte[] seed = TestVectors.FromHex(vector.Secret);
            byte[] message = TestVectors.FromHex(vector.Message);
            byte[] expected = TestVectors.FromHex(vector.Signature);
            byte[] actual = new byte[64];

            // Act
            Ed25519.Sign(seed, message, actual);

            // Assert
            Assert.Equal(expected, actual);
        }

        /// <summary>
        /// Proves that each RFC 8032 section 7.1 signature verifies under its published public key.
        /// </summary>
        /// <param name="index">The index of the vector to check.</param>
        [Theory]
        [InlineData(0)]
        [InlineData(1)]
        [InlineData(2)]
        [InlineData(3)]
        [InlineData(4)]
        public void VerifyStrict_Rfc8032Vectors_ReturnsTrue(int index)
        {
            // Arrange
            RfcVector vector = Vectors[index];
            byte[] publicKey = TestVectors.FromHex(vector.PublicKey);
            byte[] message = TestVectors.FromHex(vector.Message);
            byte[] signature = TestVectors.FromHex(vector.Signature);

            // Act
            bool verified = Ed25519.VerifyStrict(publicKey, message, signature);

            // Assert
            Assert.True(verified, "RFC 8032 vector " + index.ToString(System.Globalization.CultureInfo.InvariantCulture) + " did not verify.");
        }

        /// <summary>
        /// Proves that changing one bit of the message makes the signature fail verification.
        /// </summary>
        [Fact]
        public void VerifyStrict_ModifiedMessage_ReturnsFalse()
        {
            // Arrange
            RfcVector vector = Rfc8032Vectors.Test3;
            byte[] publicKey = TestVectors.FromHex(vector.PublicKey);
            byte[] message = TestVectors.FromHex(vector.Message);
            byte[] signature = TestVectors.FromHex(vector.Signature);
            message[0] = (byte)(message[0] ^ 0x01);

            // Act
            bool verified = Ed25519.VerifyStrict(publicKey, message, signature);

            // Assert
            Assert.False(verified);
        }

        /// <summary>
        /// Proves that changing one bit of the signature makes it fail verification.
        /// </summary>
        [Fact]
        public void VerifyStrict_ModifiedSignature_ReturnsFalse()
        {
            // Arrange
            RfcVector vector = Rfc8032Vectors.TestShaAbc;
            byte[] publicKey = TestVectors.FromHex(vector.PublicKey);
            byte[] message = TestVectors.FromHex(vector.Message);
            byte[] signature = TestVectors.FromHex(vector.Signature);
            signature[40] = (byte)(signature[40] ^ 0x10);

            // Act
            bool verified = Ed25519.VerifyStrict(publicKey, message, signature);

            // Assert
            Assert.False(verified);
        }

        /// <summary>
        /// Proves that a signature whose S equals the group order is rejected rather than reduced, so a malleable
        /// signature cannot pass.
        /// </summary>
        [Fact]
        public void VerifyStrict_ScalarEqualToGroupOrder_ReturnsFalse()
        {
            // Arrange
            RfcVector vector = Rfc8032Vectors.Test3;
            byte[] publicKey = TestVectors.FromHex(vector.PublicKey);
            byte[] message = TestVectors.FromHex(vector.Message);
            byte[] signature = TestVectors.FromHex(vector.Signature);
            byte[] groupOrder = TestVectors.FromHex("edd3f55c1a631258d69cf7a2def9de1400000000000000000000000000000010");
            groupOrder.CopyTo(signature, 32);

            // Act
            bool verified = Ed25519.VerifyStrict(publicKey, message, signature);

            // Assert
            Assert.False(verified);
        }

        /// <summary>
        /// Proves that the small order identity point is rejected as a public key.
        /// </summary>
        [Fact]
        public void VerifyStrict_IdentityPublicKey_ReturnsFalse()
        {
            // Arrange
            byte[] publicKey = new byte[32];
            publicKey[0] = 1;
            byte[] message = TestVectors.FromHex("af82");
            byte[] signature = new byte[64];

            // Act
            bool verified = Ed25519.VerifyStrict(publicKey, message, signature);

            // Assert
            Assert.False(verified);
        }

        /// <summary>
        /// Proves that a public key encoding whose y coordinate equals the field prime is rejected as non-canonical.
        /// </summary>
        [Fact]
        public void VerifyStrict_NonCanonicalPublicKey_ReturnsFalse()
        {
            // Arrange
            byte[] publicKey = TestVectors.FromHex("edffffffffffffffffffffffffffffffffffffffffffffffffffffffffffff7f");
            byte[] message = TestVectors.FromHex("af82");
            byte[] signature = new byte[64];

            // Act
            bool verified = Ed25519.VerifyStrict(publicKey, message, signature);

            // Assert
            Assert.False(verified);
        }

        /// <summary>
        /// Proves that verification returns false rather than throwing when the public key or signature has the wrong
        /// length.
        /// </summary>
        [Fact]
        public void VerifyStrict_WrongLengths_ReturnsFalse()
        {
            // Arrange
            byte[] shortPublicKey = new byte[31];
            byte[] longSignature = new byte[65];
            byte[] message = Array.Empty<byte>();

            // Act
            bool shortKeyResult = Ed25519.VerifyStrict(shortPublicKey, message, new byte[64]);
            bool longSignatureResult = Ed25519.VerifyStrict(new byte[32], message, longSignature);

            // Assert
            Assert.False(shortKeyResult);
            Assert.False(longSignatureResult);
        }

        /// <summary>
        /// Proves that a seed of the wrong length is rejected before any signing work starts.
        /// </summary>
        [Fact]
        public void Sign_WrongSeedLength_ThrowsArgumentException()
        {
            // Arrange
            byte[] shortSeed = new byte[31];
            byte[] signature = new byte[64];

            // Act
            Action sign = () => Ed25519.Sign(shortSeed, Array.Empty<byte>(), signature);

            // Assert
            Assert.Throws<ArgumentException>(sign);
        }
    }
}
