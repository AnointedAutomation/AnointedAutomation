// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Text.Json;
using AnointedAutomation.Enums;
using AnointedAutomation.Pagination;
using Xunit;

namespace AnointedAutomation.Pagination.Tests
{
    /// <summary>
    /// Unit tests for cursor tokens: valid tokens round-trip with their key, id and direction, while malformed or
    /// incompatible tokens throw CursorFormatException without ever logging the token text.
    /// </summary>
    public class CursorCodecTests
    {

        /// <summary>
        /// Proves that a token whose direction differs from the requested one throws CursorFormatException.
        /// </summary>
        [Fact]
        public void Decode_DirectionMismatch_Throws()
        {
            KeysetCursor<int, int> original = new KeysetCursor<int, int>(sortKey: 1, id: 2, direction: SortDirection.Ascending);
            string token = CursorCodec.Encode(original);
            Assert.Throws<CursorFormatException>(
                () => CursorCodec.Decode<int, int>(token, SortDirection.Descending));
        }

        /// <summary>
        /// Proves that a token missing a required field throws CursorFormatException.
        /// </summary>
        [Fact]
        public void Decode_MissingField_Throws()
        {
            string json = "{\"v\":1,\"i\":5,\"d\":\"asc\"}";
            string token = Base64UrlEncodeNonPublic(json);
            Assert.Throws<CursorFormatException>(
                () => CursorCodec.Decode<int, int>(token, SortDirection.Ascending));
        }

        /// <summary>
        /// Proves that decoding with SortDirection.None as the expected direction is refused at once and names the parameter.
        /// </summary>
        [Fact]
        public void Decode_NoneExpectedDirection_Throws()
        {
            KeysetCursor<int, int> original = new KeysetCursor<int, int>(sortKey: 1, id: 2, direction: SortDirection.Ascending);
            string token = CursorCodec.Encode(original);
            ArgumentOutOfRangeException error = Assert.Throws<ArgumentOutOfRangeException>(
                () => CursorCodec.Decode<int, int>(token, SortDirection.None));
            Assert.Equal("expectedDirection", error.ParamName);
        }

        /// <summary>
        /// Proves that a token that is not base64url throws CursorFormatException.
        /// </summary>
        [Fact]
        public void Decode_NotBase64_Throws()
        {
            CursorFormatException error = Assert.Throws<CursorFormatException>(
                () => CursorCodec.Decode<int, int>("not valid base64!!!", SortDirection.Ascending));
            Assert.NotNull(error.InnerException);
        }

        /// <summary>
        /// Proves that a token that decodes from base64url but is not JSON throws CursorFormatException.
        /// </summary>
        [Fact]
        public void Decode_NotJson_Throws()
        {
            string nonJson = "hello";
            string token = Base64UrlEncodeNonPublic(nonJson);
            CursorFormatException error = Assert.Throws<CursorFormatException>(
                () => CursorCodec.Decode<int, int>(token, SortDirection.Ascending));
            Assert.IsAssignableFrom<JsonException>(error.InnerException);
        }

        /// <summary>
        /// Proves that a token with version 2 throws CursorFormatException.
        /// </summary>
        [Fact]
        public void Decode_Version2_Throws()
        {
            string json = "{\"v\":2,\"k\":1,\"i\":2,\"d\":\"asc\"}";
            string token = Base64UrlEncodeNonPublic(json);
            Assert.Throws<CursorFormatException>(
                () => CursorCodec.Decode<int, int>(token, SortDirection.Ascending));
        }

        /// <summary>
        /// Proves that a DateTimeOffset key and a Guid id round-trip through an encoded cursor token unchanged,
        /// including the descending direction.
        /// </summary>
        [Fact]
        public void RoundTrip_DateTimeOffsetKeyGuidId_Equal()
        {
            DateTimeOffset key = new DateTimeOffset(2026, 12, 17, 1, 57, 0, TimeSpan.Zero);
            Guid id = Guid.Parse("12345678-1234-1234-1234-123456789abc");
            KeysetCursor<DateTimeOffset, Guid> original = new KeysetCursor<DateTimeOffset, Guid>(key, id, SortDirection.Descending);
            string token = CursorCodec.Encode(original);
            KeysetCursor<DateTimeOffset, Guid> decoded = CursorCodec.Decode<DateTimeOffset, Guid>(token, SortDirection.Descending);

            Assert.Equal(key, decoded.SortKey);
            Assert.Equal(id, decoded.Id);
            Assert.Equal(SortDirection.Descending, decoded.Direction);
        }

        /// <summary>
        /// Proves that an int key and a string id round-trip through an encoded cursor token unchanged.
        /// </summary>
        [Fact]
        public void RoundTrip_IntKeyStringId_Equal()
        {
            KeysetCursor<int, string> original = new KeysetCursor<int, string>(sortKey: 7, id: "abc", direction: SortDirection.Ascending);
            string token = CursorCodec.Encode(original);
            KeysetCursor<int, string> decoded = CursorCodec.Decode<int, string>(token, SortDirection.Ascending);

            Assert.Equal(7, decoded.SortKey);
            Assert.Equal("abc", decoded.Id);
            Assert.Equal(SortDirection.Ascending, decoded.Direction);
        }

        private static string Base64UrlEncodeNonPublic(string text)
        {
            byte[] bytes = System.Text.Encoding.UTF8.GetBytes(text);
            string base64 = Convert.ToBase64String(bytes);
            return base64.Replace('+', '-').Replace('/', '_').TrimEnd('=');
        }

    }
}
