// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.IO;
using System.Text.Json;
using Xunit;

namespace AnointedAutomation.Cryptography.Tests
{
    /// <summary>
    /// Proves the two behaviours every vector test relies on: hex text decodes to the same bytes in either case, and
    /// a missing vector file is an error rather than an empty document.
    /// </summary>
    public class TestVectorsTests
    {
        /// <summary>
        /// Proves that a hexadecimal string of odd length is rejected instead of being truncated or padded.
        /// </summary>
        [Fact]
        public void FromHex_OddLength_ThrowsFormatException()
        {
            // Arrange
            string hex = "abc";

            // Act
            Action decode = () => TestVectors.FromHex(hex);

            // Assert
            Assert.Throws<FormatException>(decode);
        }

        /// <summary>
        /// Proves that the same hex digits decode to the same bytes whether they are written in upper or lower case,
        /// which lets the corpus keep the case of its upstream source.
        /// </summary>
        [Fact]
        public void FromHex_UpperAndLowerCase_ReturnsSameBytes()
        {
            // Arrange
            string upper = "00FFAB";
            string lower = "00ffab";

            // Act
            byte[] upperBytes = TestVectors.FromHex(upper);
            byte[] lowerBytes = TestVectors.FromHex(lower);

            // Assert
            Assert.Equal(new byte[] { 0x00, 0xFF, 0xAB }, upperBytes);
            Assert.Equal(upperBytes, lowerBytes);
        }

        /// <summary>
        /// Proves that a vector file that is not on disk raises a file-not-found error, so a mistyped name cannot pass
        /// as an empty corpus.
        /// </summary>
        [Fact]
        public void Load_MissingFile_Throws()
        {
            // Arrange
            string missing = "no_such_vector_file.json";

            // Act
            Action load = () => TestVectors.Load("Wycheproof", missing);

            // Assert
            Assert.Throws<FileNotFoundException>(load);
        }

        /// <summary>
        /// Proves that the loader reads a committed vector file and returns its JSON, so later tests can trust the
        /// group and file path form.
        /// </summary>
        [Fact]
        public void Load_CommittedWycheproofFile_ReturnsJson()
        {
            // Arrange
            string group = "Wycheproof";
            string file = "x25519_test.json";

            // Act
            using JsonDocument document = TestVectors.Load(group, file);

            // Assert
            Assert.Equal(JsonValueKind.Object, document.RootElement.ValueKind);
            Assert.True(document.RootElement.TryGetProperty("testGroups", out JsonElement groups));
            Assert.Equal(JsonValueKind.Array, groups.ValueKind);
        }
    }
}
