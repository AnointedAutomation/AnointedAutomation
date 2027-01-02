// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Text.Json;
using AnointedAutomation.Enums;
using AnointedAutomation.Logging;

namespace AnointedAutomation.Pagination
{
    /// <summary>
    /// Encodes and decodes versioned, round-trippable cursor tokens for keyset pagination. A token is the JSON
    /// <c>{"v":1,"k":&lt;sortKey&gt;,"i":&lt;id&gt;,"d":"asc"|"desc"}</c>, base64url-encoded without padding.
    /// </summary>
    public static class CursorCodec
    {

        private const string AaDuplicateLiteral1 = "Malformed pagination cursor";
        private const string AaDuplicateLiteral2 = "length";
        /// <summary>
        /// Decodes a cursor token and checks that its direction matches <paramref name="expectedDirection"/>.
        /// </summary>
        /// <param name="token">The cursor token produced by <see cref="Encode{TSortKey,TId}"/>.</param>
        /// <param name="expectedDirection">The direction the cursor must have been created with.</param>
        /// <typeparam name="TSortKey">The sort key type.</typeparam>
        /// <typeparam name="TId">The unique tie-breaker id type.</typeparam>
        /// <returns>The decoded cursor.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="token"/> is null.</exception>
        /// <exception cref="CursorFormatException">The token is bad base64url, bad JSON, missing a field, wrongly typed,
        /// an unsupported version, or a direction different from <paramref name="expectedDirection"/>.</exception>
        public static KeysetCursor<TSortKey, TId> Decode<TSortKey, TId>(string token, SortDirection expectedDirection)
            where TSortKey : IComparable<TSortKey>
            where TId : IComparable<TId>
        {
            if (expectedDirection == SortDirection.None)
            {
                throw new ArgumentOutOfRangeException(nameof(expectedDirection), expectedDirection, "The expected cursor direction must not be None.");
            }

            if (token == null)
            {
                throw new ArgumentNullException(nameof(token), "The cursor token must not be null.");
            }

            string json = DecodeBase64Token(token);
            using JsonDocument document = ParseJsonDocument(token, json);
            JsonElement root = document.RootElement;

            if (root.ValueKind != JsonValueKind.Object)
            {
                throw new CursorFormatException("The cursor token is not a JSON object.");
            }

            ValidateVersion(root);
            JsonElement keyElement = GetCursorValue(root, "k");
            JsonElement idElement = GetCursorValue(root, "i");
            SortDirection cursorDirection = DecodeDirection(root, expectedDirection);

            TSortKey sortKey = DeserializeCursorValue<TSortKey>(keyElement, token, "k");
            TId itemId = DeserializeCursorValue<TId>(idElement, token, "i");

            return new KeysetCursor<TSortKey, TId>(sortKey, itemId, cursorDirection);
        }

        /// <summary>
        /// Encodes a cursor into a base64url token without padding.
        /// </summary>
        /// <param name="cursor">The cursor to encode.</param>
        /// <typeparam name="TSortKey">The sort key type.</typeparam>
        /// <typeparam name="TId">The unique tie-breaker id type.</typeparam>
        /// <returns>The cursor token.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="cursor"/> is null.</exception>
        public static string Encode<TSortKey, TId>(KeysetCursor<TSortKey, TId> cursor)
            where TSortKey : IComparable<TSortKey>
            where TId : IComparable<TId>
        {
            if (cursor == null)
            {
                throw new ArgumentNullException(nameof(cursor), "The cursor must not be null.");
            }

            string direction = cursor.Direction == SortDirection.Ascending ? "asc" : "desc";
            string sortKeyJson = JsonSerializer.Serialize<TSortKey>(cursor.SortKey);
            string idJson = JsonSerializer.Serialize<TId>(cursor.Id);

            string json = "{\"v\":1,\"k\":" + sortKeyJson + ",\"i\":" + idJson + ",\"d\":\"" + direction + "\"}";
            byte[] bytes = System.Text.Encoding.UTF8.GetBytes(json);
            return Base64UrlEncode(bytes);
        }

        private static string Base64UrlDecodeToString(string base64Url)
        {
            string base64 = base64Url.Replace('-', '+').Replace('_', '/');
            int remainder = base64.Length % 4;
            if (remainder == 2)
            {
                base64 += "==";
            }
            else if (remainder == 3)
            {
                base64 += "=";
            }

            byte[] bytes = Convert.FromBase64String(base64);
            return System.Text.Encoding.UTF8.GetString(bytes);
        }

        private static string Base64UrlEncode(byte[] bytes)
        {
            string base64 = Convert.ToBase64String(bytes);
            return base64.Replace('+', '-').Replace('/', '_').TrimEnd('=');
        }

        private static string DecodeBase64Token(string token)
        {
            try
            {
                return Base64UrlDecodeToString(token);
            }
            catch (FormatException ex)
            {
                LogMessage.Warning(AaDuplicateLiteral1, ex, (AaDuplicateLiteral2, token.Length));
                throw new CursorFormatException("The cursor token is not valid base64url.", ex);
            }
        }

        private static SortDirection DecodeDirection(JsonElement root, SortDirection expectedDirection)
        {
            if (!root.TryGetProperty("d", out JsonElement directionElement)
                || directionElement.ValueKind != JsonValueKind.String)
            {
                throw new CursorFormatException("The cursor token is missing field 'd' or it is not a string.");
            }

            string? directionText = directionElement.GetString();
            if (directionText == null)
            {
                throw new CursorFormatException("The cursor token field 'd' is null.");
            }

            SortDirection cursorDirection;
            if (directionText.Equals("asc", StringComparison.Ordinal))
            {
                cursorDirection = SortDirection.Ascending;
            }
            else if (directionText.Equals("desc", StringComparison.Ordinal))
            {
                cursorDirection = SortDirection.Descending;
            }
            else
            {
                throw new CursorFormatException("The cursor token field 'd' is '" + directionText + "', expected 'asc' or 'desc'.");
            }

            string expectedText = expectedDirection == SortDirection.Ascending ? "asc" : "desc";
            if (!string.Equals(directionText, expectedText, StringComparison.Ordinal))
            {
                throw new CursorFormatException("The cursor token direction " + directionText + " does not match the requested direction " + expectedText + ".");
            }

            return cursorDirection;
        }

        private static TValue DeserializeCursorValue<TValue>(JsonElement element, string token, string field)
            where TValue : IComparable<TValue>
        {
            try
            {
                TValue? value = JsonSerializer.Deserialize<TValue>(element.GetRawText());
                if (object.ReferenceEquals(value, null))
                {
                    throw new CursorFormatException("The cursor token field '" + field + "' is null.");
                }

                return value;
            }
            catch (JsonException ex)
            {
                LogMessage.Warning(AaDuplicateLiteral1, ex, (AaDuplicateLiteral2, token.Length));
                throw new CursorFormatException("The cursor token field '" + field + "' is not valid.", ex);
            }
        }

        private static JsonElement GetCursorValue(JsonElement root, string field)
        {
            if (!root.TryGetProperty(field, out JsonElement element)
                || element.ValueKind == JsonValueKind.Undefined
                || element.ValueKind == JsonValueKind.Null)
            {
                throw new CursorFormatException("The cursor token is missing field '" + field + "'.");
            }

            return element;
        }

        private static JsonDocument ParseJsonDocument(string token, string json)
        {
            try
            {
                return JsonDocument.Parse(json);
            }
            catch (JsonException ex)
            {
                LogMessage.Warning(AaDuplicateLiteral1, ex, (AaDuplicateLiteral2, token.Length));
                throw new CursorFormatException("The cursor token is not valid JSON.", ex);
            }
        }

        private static void ValidateVersion(JsonElement root)
        {
            if (!root.TryGetProperty("v", out JsonElement versionElement) || !versionElement.TryGetInt32(out int version))
            {
                throw new CursorFormatException("The cursor token is missing field 'v' or it is not an integer.");
            }

            if (version != 1)
            {
                throw new CursorFormatException("Unsupported cursor version " + version + ".");
            }
        }
    }
}
