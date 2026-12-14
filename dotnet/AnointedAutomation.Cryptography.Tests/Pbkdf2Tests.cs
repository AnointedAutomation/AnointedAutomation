// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using Xunit;

namespace AnointedAutomation.Cryptography.Tests
{
    /// <summary>
    /// Proves PBKDF2-HMAC-SHA-256 against the RFC 7914 section 11 vectors and proves the salt and iteration rules of the
    /// public API.
    /// </summary>
    public class Pbkdf2Tests
    {
        /// <summary>
        /// Proves the RFC 7914 section 11 vector with one iteration, where the salt is four bytes and therefore uses the
        /// internal raw password overload instead of the public eight byte minimum.
        /// </summary>
        [Fact]
        public void DeriveSha256_Rfc7914OneIteration_ReturnsExpectedOutput()
        {
            // Arrange
            byte[] password = System.Text.Encoding.UTF8.GetBytes("passwd");
            byte[] salt = System.Text.Encoding.UTF8.GetBytes("salt");
            byte[] expected = TestVectors.FromHex("55ac046e56e3089fec1691c22544b605f94185216dde0465e68b9d57c20dacbc49ca9cccf179b645991664b39d77ef317c71b845b1e30bd509112041d3a19783");
            byte[] actual = new byte[64];

            // Act
            Pbkdf2.DeriveSha256Raw(password, salt, 1, actual);

            // Assert
            Assert.Equal(expected, actual);
        }

        /// <summary>
        /// Proves the RFC 7914 section 11 vector with 80000 iterations, which exercises a long running PRF chain.
        /// </summary>
        [Fact]
        public void DeriveSha256_Rfc7914EightyThousandIterations_ReturnsExpectedOutput()
        {
            // Arrange
            byte[] password = System.Text.Encoding.UTF8.GetBytes("Password");
            byte[] salt = System.Text.Encoding.UTF8.GetBytes("NaCl");
            byte[] expected = TestVectors.FromHex("4ddcd8f60b98be21830cee5ef22701f9641a4418d04c0414aeff08876b34ab56a1d425a1225833549adb841b51c9b3176a272bdebba1d078478f62b397f33c8d");
            byte[] actual = new byte[64];

            // Act
            Pbkdf2.DeriveSha256Raw(password, salt, 80000, actual);

            // Assert
            Assert.Equal(expected, actual);
        }

        /// <summary>
        /// Proves that the public string overload encodes the password as UTF-8 and produces the same bytes as the raw
        /// overload for an ASCII password.
        /// </summary>
        [Fact]
        public void DeriveSha256_StringAndRawAsciiPassword_ReturnSameOutput()
        {
            // Arrange
            byte[] salt = TestVectors.FromHex("00010203040506070809");
            byte[] fromString = new byte[32];
            byte[] fromRaw = new byte[32];

            // Act
            Pbkdf2.DeriveSha256(TestPassphrases.Pbkdf2Short, salt, 1000, fromString);
            Pbkdf2.DeriveSha256(System.Text.Encoding.UTF8.GetBytes(TestPassphrases.Pbkdf2Short), salt, 1000, fromRaw);

            // Assert
            Assert.Equal(fromRaw, fromString);
        }

        /// <summary>
        /// Proves that a salt shorter than the RFC 8018 minimum of eight bytes is rejected by the public API.
        /// </summary>
        [Fact]
        public void DeriveSha256_ShortSalt_ThrowsArgumentException()
        {
            // Arrange
            byte[] salt = new byte[7];
            byte[] output = new byte[32];

            // Act
            Action derive = () => Pbkdf2.DeriveSha256("password", salt, 1, output);

            // Assert
            Assert.Throws<ArgumentException>(derive);
        }

        /// <summary>
        /// Proves that an iteration count below one is rejected with the documented exception.
        /// </summary>
        [Fact]
        public void DeriveSha256_ZeroIterations_ThrowsArgumentOutOfRangeException()
        {
            // Arrange
            byte[] salt = new byte[8];
            byte[] output = new byte[32];

            // Act
            Action derive = () => Pbkdf2.DeriveSha512("password", salt, 0, output);

            // Assert
            Assert.Throws<ArgumentOutOfRangeException>(derive);
        }

        /// <summary>
        /// Proves that the recovery iteration count is above the OWASP 2023 minimum for PBKDF2-HMAC-SHA-512.
        /// </summary>
        [Fact]
        public void RecoveryIterations_Value_IsAboveOwaspMinimum()
        {
            // Arrange
            int owaspMinimum = 210000;

            // Act
            int configured = Pbkdf2.RecoveryIterations;

            // Assert
            Assert.True(configured > owaspMinimum);
        }

#if DEBUG
        /// <summary>
        /// Proves that the <see cref="ReadOnlySpan{T}"/> password overload derives exactly the same key as the UTF-8
        /// string overload, and that the password copy the string overload allocates is zeroed, so a caller can keep the
        /// password in a pinned buffer it zeroes itself and the library never leaves a password copy on the heap.
        /// </summary>
        [Fact]
        public void DeriveSha256_WithSpanPassword_MatchesTheStringOverload()
        {
            // Arrange
            string password = TestPassphrases.Pbkdf2;
            byte[] passwordBytes = System.Text.Encoding.UTF8.GetBytes(password);
            byte[] salt = TestVectors.FromHex("00010203040506070809");
            byte[] fromString = new byte[32];
            byte[] fromSpan = new byte[32];
            byte[][] before = SecretTrace.Snapshot();

            // Act
            Pbkdf2.DeriveSha256(password, salt, 1000, fromString);
            Pbkdf2.DeriveSha256(passwordBytes, salt, 1000, fromSpan);
            byte[][] after = SecretTrace.Snapshot();

            // Assert
            Assert.Equal(fromString, fromSpan);
            ZeroingTests.AssertNewBuffersAreZero(before, after);
        }
#endif
    }
}
