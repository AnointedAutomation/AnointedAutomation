// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using Xunit;

namespace AnointedAutomation.Cryptography.Tests
{
    /// <summary>
    /// Proves X25519 against the RFC 7748 section 5.2 scalar multiplication vectors, the iteration vectors and the
    /// section 6.1 Diffie-Hellman example.
    /// </summary>
    public class X25519Tests
    {
        /// <summary>
        /// Proves the first RFC 7748 section 5.2 vector for a scalar multiplication with an arbitrary u-coordinate.
        /// </summary>
        [Fact]
        public void ScalarMultiply_FirstRfc7748Vector_ReturnsExpectedOutput()
        {
            // Arrange
            byte[] scalar = TestVectors.FromHex("a546e36bf0527c9d3b16154b82465edd62144c0ac1fc5a18506a2244ba449ac4");
            byte[] u = TestVectors.FromHex("e6db6867583030db3594c1a424b15f7c726624ec26b3353b10a903a6d0ab1c4c");
            byte[] expected = TestVectors.FromHex("c3da55379de9c6908e94ea4df28d084f32eccf03491c71f754b4075577a28552");
            byte[] actual = new byte[32];

            // Act
            bool agreed = X25519.TryAgree(scalar, u, actual);

            // Assert
            Assert.True(agreed);
            Assert.Equal(expected, actual);
        }

        /// <summary>
        /// Proves the second RFC 7748 section 5.2 vector, whose u-coordinate has the high bit set before masking.
        /// </summary>
        [Fact]
        public void ScalarMultiply_SecondRfc7748Vector_ReturnsExpectedOutput()
        {
            // Arrange
            byte[] scalar = TestVectors.FromHex("4b66e9d4d1b4673c5ad22691957d6af5c11b6421e0ea01d42ca4169e7918ba0d");
            byte[] u = TestVectors.FromHex("e5210f12786811d3f4b7959d0538ae2c31dbe7106fc03c3efc4cd549c715a493");
            byte[] expected = TestVectors.FromHex("95cbde9476e8907d7aade45cb4b873f88b595a68799fa152e6f8f7647aac7957");
            byte[] actual = new byte[32];

            // Act
            bool agreed = X25519.TryAgree(scalar, u, actual);

            // Assert
            Assert.True(agreed);
            Assert.Equal(expected, actual);
        }

        /// <summary>
        /// Proves the RFC 7748 section 5.2 iteration result after one call, starting from the base point.
        /// </summary>
        [Fact]
        public void Iterate_OneIteration_ReturnsExpectedOutput()
        {
            // Arrange
            byte[] expected = TestVectors.FromHex("422c8e7a6227d7bca1350b3e2bb7279f7897b87bb6854b783c60e80311ae3079");

            // Act
            byte[] actual = Iterate(1);

            // Assert
            Assert.Equal(expected, actual);
        }

        /// <summary>
        /// Proves the RFC 7748 section 5.2 iteration result after one thousand calls, where each call feeds the previous
        /// result back in as both scalar and u-coordinate.
        /// </summary>
        [Fact]
        public void Iterate_OneThousandIterations_ReturnsExpectedOutput()
        {
            // Arrange
            byte[] expected = TestVectors.FromHex("684cf59ba83309552800ef566f2f4d3c1c3887c49360e3875f2eb94d99532c51");

            // Act
            byte[] actual = Iterate(1000);

            // Assert
            Assert.Equal(expected, actual);
        }

        /// <summary>
        /// Proves the RFC 7748 section 5.2 one million iteration vector, which runs only when the person running the
        /// tests sets RUN_SLOW_VECTORS to 1 because it takes minutes.
        /// </summary>
        [Fact]
        public void Iterate_OneMillionIterations_WhenSlowVectorsEnabled_ReturnsExpectedOutput()
        {
            // Arrange
            if (!string.Equals(Environment.GetEnvironmentVariable("RUN_SLOW_VECTORS"), "1", StringComparison.Ordinal))
            {
                return;
            }

            byte[] expected = TestVectors.FromHex("7c3911e0ab2586fd864497297e575e6f3bc601c0883c30df5f4dd2d24f665424");

            // Act
            byte[] actual = Iterate(1000000);

            // Assert
            Assert.Equal(expected, actual);
        }

        /// <summary>
        /// Proves the RFC 7748 section 6.1 Diffie-Hellman example: both sides derive the same shared secret from the
        /// published private and public keys.
        /// </summary>
        [Fact]
        public void TryAgree_Rfc7748DiffieHellmanExample_ReturnsSharedSecretForBothSides()
        {
            // Arrange
            byte[] alicePrivate = TestVectors.FromHex("77076d0a7318a57d3c16c17251b26645df4c2f87ebc0992ab177fba51db92c2a");
            byte[] alicePublic = TestVectors.FromHex("8520f0098930a754748b7ddcb43ef75a0dbf3a0d26381af4eba4a98eaa9b4e6a");
            byte[] bobPrivate = TestVectors.FromHex("5dab087e624a8a4b79e17f8b83800ee66f3bb1292618b6fd1c2f8b27ff88e0eb");
            byte[] bobPublic = TestVectors.FromHex("de9edb7d7b7dc1b4d35b61c2ece435373f8343c85b78674dadfc7e146f882b4f");
            byte[] expected = TestVectors.FromHex("4a5d9d5ba4ce2de1728e3bf480350f25e07e21c947d19e3376f09b3c1e161742");
            byte[] derivedAlice = new byte[32];
            byte[] derivedBob = new byte[32];
            byte[] sharedAlice = new byte[32];
            byte[] sharedBob = new byte[32];

            // Act
            X25519.PublicKeyFromPrivate(alicePrivate, derivedAlice);
            X25519.PublicKeyFromPrivate(bobPrivate, derivedBob);
            bool aliceAgreed = X25519.TryAgree(alicePrivate, bobPublic, sharedAlice);
            bool bobAgreed = X25519.TryAgree(bobPrivate, alicePublic, sharedBob);

            // Assert
            Assert.Equal(alicePublic, derivedAlice);
            Assert.Equal(bobPublic, derivedBob);
            Assert.True(aliceAgreed);
            Assert.True(bobAgreed);
            Assert.Equal(expected, sharedAlice);
            Assert.Equal(expected, sharedBob);
        }

        /// <summary>
        /// Proves that a low order public key, which produces the all-zero shared secret, is reported as a failure and
        /// leaves no secret behind in the destination.
        /// </summary>
        [Fact]
        public void TryAgree_LowOrderPublicKey_ReturnsFalseAndZeroesSharedSecret()
        {
            // Arrange
            byte[] privateKey = TestVectors.FromHex("77076d0a7318a57d3c16c17251b26645df4c2f87ebc0992ab177fba51db92c2a");
            byte[] lowOrderPublic = new byte[32];
            byte[] sharedSecret = new byte[32];
            sharedSecret.AsSpan().Fill(0xAA);

            // Act
            bool agreed = X25519.TryAgree(privateKey, lowOrderPublic, sharedSecret);

            // Assert
            Assert.False(agreed);
            Assert.Equal(new byte[32], sharedSecret);
        }

        /// <summary>
        /// Proves that a generated key pair derives the same public key it returned.
        /// </summary>
        [Fact]
        public void GenerateKeyPair_ThenPublicKeyFromPrivate_ReturnsSamePublicKey()
        {
            // Arrange
            byte[] privateKey = new byte[32];
            byte[] publicKey = new byte[32];
            byte[] derived = new byte[32];

            // Act
            X25519.GenerateKeyPair(privateKey, publicKey);
            X25519.PublicKeyFromPrivate(privateKey, derived);

            // Assert
            Assert.Equal(publicKey, derived);
        }

        private static byte[] Iterate(int iterations)
        {
            byte[] scalar = new byte[32];
            byte[] u = new byte[32];
            scalar[0] = 9;
            u[0] = 9;
            byte[] result = new byte[32];
            for (int index = 0; index < iterations; index++)
            {
                bool agreed = X25519.TryAgree(scalar, u, result);
                Assert.True(agreed, "Iteration " + index.ToString(System.Globalization.CultureInfo.InvariantCulture) + " produced the all-zero shared secret.");
                u = scalar;
                scalar = result;
                result = new byte[32];
            }

            return scalar;
        }
    }
}
