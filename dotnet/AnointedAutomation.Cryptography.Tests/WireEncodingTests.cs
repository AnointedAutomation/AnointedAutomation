// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using Xunit;

namespace AnointedAutomation.Cryptography.Tests
{
    /// <summary>
    /// Proves the base64, hexadecimal and wire integer helpers: canonical output, strict decoding rules and the
    /// big-endian length prefixed reads and writes.
    /// </summary>
    public class WireEncodingTests
    {
        /// <summary>
        /// Proves that standard base64 round trips with padding for all three remainder lengths.
        /// </summary>
        [Fact]
        public void Base64_OneTwoThreeBytes_RoundTripsWithPadding()
        {
            // Arrange
            byte[] one = TestVectors.FromHex("00");
            byte[] two = TestVectors.FromHex("0001");
            byte[] three = TestVectors.FromHex("000102");

            // Act
            string oneText = WireEncoding.ToBase64(one);
            string twoText = WireEncoding.ToBase64(two);
            string threeText = WireEncoding.ToBase64(three);
            bool oneOk = WireEncoding.TryFromBase64Strict(oneText, out byte[] oneBack);
            bool twoOk = WireEncoding.TryFromBase64Strict(twoText, out byte[] twoBack);
            bool threeOk = WireEncoding.TryFromBase64Strict(threeText, out byte[] threeBack);

            // Assert
            Assert.Equal("AA==", oneText);
            Assert.Equal("AAE=", twoText);
            Assert.Equal("AAEC", threeText);
            Assert.True(oneOk && twoOk && threeOk);
            Assert.Equal(one, oneBack);
            Assert.Equal(two, twoBack);
            Assert.Equal(three, threeBack);
        }

        /// <summary>
        /// Proves that whitespace, a missing pad, a wrong length and a non-zero trailing bit are rejected by the strict
        /// base64 decoder.
        /// </summary>
        [Fact]
        public void TryFromBase64Strict_MalformedText_ReturnsFalse()
        {
            // Arrange
            string whitespace = "AA =\n";
            string missingPadding = "AAE";
            string wrongLength = "A";
            string nonZeroTrailingBits = "AB==";
            string urlAlphabet = "_-==";

            // Act
            bool whitespaceOk = WireEncoding.TryFromBase64Strict(whitespace, out _);
            bool missingPaddingOk = WireEncoding.TryFromBase64Strict(missingPadding, out _);
            bool wrongLengthOk = WireEncoding.TryFromBase64Strict(wrongLength, out _);
            bool trailingOk = WireEncoding.TryFromBase64Strict(nonZeroTrailingBits, out _);
            bool alphabetOk = WireEncoding.TryFromBase64Strict(urlAlphabet, out _);

            // Assert
            Assert.False(whitespaceOk);
            Assert.False(missingPaddingOk);
            Assert.False(wrongLengthOk);
            Assert.False(trailingOk);
            Assert.False(alphabetOk);
        }

        /// <summary>
        /// Proves that hexadecimal output is lower case and that both cases decode to the same bytes.
        /// </summary>
        [Fact]
        public void Hex_EncodeAndDecode_RoundTripsBothCases()
        {
            // Arrange
            byte[] bytes = TestVectors.FromHex("00abcdef");
            string lower = WireEncoding.ToHex(bytes);
            string upper = "00ABCDEF";

            // Act
            bool lowerOk = WireEncoding.TryFromHex(lower, out byte[] lowerBack);
            bool upperOk = WireEncoding.TryFromHex(upper, out byte[] upperBack);

            // Assert
            Assert.Equal("00abcdef", lower);
            Assert.True(lowerOk && upperOk);
            Assert.Equal(bytes, lowerBack);
            Assert.Equal(bytes, upperBack);
        }

        /// <summary>
        /// Proves that odd length or non-hexadecimal text is rejected without throwing.
        /// </summary>
        [Fact]
        public void TryFromHex_MalformedText_ReturnsFalse()
        {
            // Arrange
            string odd = "abc";
            string invalid = "zz";

            // Act
            bool oddOk = WireEncoding.TryFromHex(odd, out _);
            bool invalidOk = WireEncoding.TryFromHex(invalid, out _);

            // Assert
            Assert.False(oddOk);
            Assert.False(invalidOk);
        }

        /// <summary>
        /// Proves that the wire writer stores integers big-endian and that the reader parses them back.
        /// </summary>
        [Fact]
        public void WireWriterAndReader_Integers_RoundTripBigEndian()
        {
            // Arrange
            byte[] buffer = new byte[32];
            WireWriter writer = new WireWriter(buffer);

            // Act
            bool wrote = writer.TryWriteU8(0x12)
                && writer.TryWriteU16(0x3456)
                && writer.TryWriteU32(0x789abcde)
                && writer.TryWriteU64(0x0f1e2d3c4b5a6978);
            bool readAll = TryReadAll(buffer, writer.Position, out byte u8, out ushort u16, out uint u32, out ulong u64);

            // Assert
            Assert.True(wrote);
            Assert.True(readAll);
            Assert.Equal(0x12, u8);
            Assert.Equal(0x3456, u16);
            Assert.Equal(0x789abcdeU, u32);
            Assert.Equal(0x0f1e2d3c4b5a6978UL, u64);
        }

        /// <summary>
        /// Proves that a length prefix larger than the remaining bytes, and a read past the end, both return false
        /// instead of throwing.
        /// </summary>
        [Fact]
        public void WireReader_ShortInput_ReturnsFalse()
        {
            // Arrange
            byte[] truncatedString = { 5, 1, 2 };
            byte[] truncatedInteger = { 1 };
            WireReader stringReader = new WireReader(truncatedString);
            WireReader integerReader = new WireReader(truncatedInteger);

            // Act
            bool stringOk = stringReader.TryReadByteString(out _);
            bool integerOk = integerReader.TryReadU32(out _);

            // Assert
            Assert.False(stringOk);
            Assert.False(integerOk);
        }

        /// <summary>
        /// Proves that a length prefixed byte string round trips and that its prefix is one byte.
        /// </summary>
        [Fact]
        public void WireWriterAndReader_ByteString_RoundTripsWithOneBytePrefix()
        {
            // Arrange
            byte[] value = TestVectors.FromHex("0102030405");
            byte[] buffer = new byte[16];
            WireWriter writer = new WireWriter(buffer);

            // Act
            bool wrote = writer.TryWriteByteString(value);
            WireReader reader = new WireReader(buffer);
            bool read = reader.TryReadByteString(out ReadOnlySpan<byte> actual);

            // Assert
            Assert.True(wrote);
            Assert.True(read);
            Assert.Equal(5, buffer[0]);
            Assert.Equal(value, actual.ToArray());
        }

        private static bool TryReadAll(byte[] buffer, int length, out byte u8, out ushort u16, out uint u32, out ulong u64)
        {
            WireReader reader = new WireReader(buffer.AsSpan(0, length));
            bool readU8 = reader.TryReadU8(out u8);
            bool readU16 = reader.TryReadU16(out u16);
            bool readU32 = reader.TryReadU32(out u32);
            bool readU64 = reader.TryReadU64(out u64);
            return readU8 && readU16 && readU32 && readU64;
        }
    }
}
