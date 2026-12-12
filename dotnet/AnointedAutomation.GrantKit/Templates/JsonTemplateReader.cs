// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Text;
using System.Text.Json;

namespace AnointedAutomation.GrantKit.Templates
{
    /// <summary>
    /// Reads template JSON into a <see cref="TemplateNode"/> tree, with a line and column on every node. Numbers and
    /// booleans keep their raw text, so the builder decides what a value means.
    /// </summary>
    internal static class JsonTemplateReader
    {
        /// <summary>Reads one JSON value.</summary>
        /// <param name="json">The whole JSON text. Not blank.</param>
        /// <returns>The root node.</returns>
        /// <exception cref="GrantKitFormatException">An object repeats a key, or text follows the value.</exception>
        /// <exception cref="JsonException">The text is not valid JSON.</exception>
        internal static TemplateNode Read(string json)
        {
            if (json == null)
            {
                throw new ArgumentNullException(nameof(json));
            }
            byte[] bytes = Encoding.UTF8.GetBytes(json);
            JsonReaderOptions options = new JsonReaderOptions
            {
                CommentHandling = JsonCommentHandling.Disallow,
                AllowTrailingCommas = false,
                MaxDepth = 64,
            };
            Utf8JsonReader reader = new Utf8JsonReader(bytes, options);
            bool moved = reader.Read();
            if (!moved)
            {
                throw new GrantKitFormatException("The JSON template holds no value.", 1, 1);
            }
            TemplateNode root = ReadValue(ref reader, bytes);
            if (reader.Read())
            {
                throw new GrantKitFormatException(
                    "A JSON template holds one value; text follows it.",
                    LineOf(bytes, reader.TokenStartIndex),
                    ColumnOf(bytes, reader.TokenStartIndex));
            }
            return root;
        }

        private static TemplateNode ReadValue(ref Utf8JsonReader reader, byte[] bytes)
        {
            int line = LineOf(bytes, reader.TokenStartIndex);
            int column = ColumnOf(bytes, reader.TokenStartIndex);
            if (reader.TokenType == JsonTokenType.StartObject)
            {
                return ReadObject(ref reader, bytes, line, column);
            }
            if (reader.TokenType == JsonTokenType.StartArray)
            {
                return ReadArray(ref reader, bytes, line, column);
            }
            if (reader.TokenType == JsonTokenType.True)
            {
                return TemplateNode.CreateScalar("true", line, column);
            }
            if (reader.TokenType == JsonTokenType.False)
            {
                return TemplateNode.CreateScalar("false", line, column);
            }
            if (reader.TokenType == JsonTokenType.Null)
            {
                return TemplateNode.CreateScalar(null, line, column);
            }
            if (reader.TokenType == JsonTokenType.String)
            {
                return TemplateNode.CreateScalar(reader.GetString(), line, column);
            }
            if (reader.TokenType == JsonTokenType.Number)
            {
                return TemplateNode.CreateScalar(
                    Encoding.UTF8.GetString(reader.ValueSpan),
                    line,
                    column);
            }
            throw new GrantKitFormatException(
                "A JSON value is missing at this position.",
                line,
                column);
        }

        private static TemplateNode ReadObject(ref Utf8JsonReader reader, byte[] bytes, int line, int column)
        {
            List<KeyValuePair<string, TemplateNode>> entries = new List<KeyValuePair<string, TemplateNode>>();
            HashSet<string> keys = new HashSet<string>(StringComparer.Ordinal);
            while (reader.Read())
            {
                if (reader.TokenType == JsonTokenType.EndObject)
                {
                    break;
                }
                int keyLine = LineOf(bytes, reader.TokenStartIndex);
                int keyColumn = ColumnOf(bytes, reader.TokenStartIndex);
                if (reader.TokenType != JsonTokenType.PropertyName)
                {
                    throw new GrantKitFormatException(
                        "A JSON object needs a property name here.",
                        keyLine,
                        keyColumn);
                }
                string? key = reader.GetString();
                if (key == null)
                {
                    throw new GrantKitFormatException(
                        "A JSON property name must not be null.",
                        keyLine,
                        keyColumn);
                }
                if (!keys.Add(key))
                {
                    throw new GrantKitFormatException(
                        "Duplicate key '" + key + "' in a JSON object.",
                        keyLine,
                        keyColumn);
                }
                bool moved = reader.Read();
                if (!moved)
                {
                    throw new GrantKitFormatException(
                        "JSON ends before the value of '" + key + "'.",
                        keyLine,
                        keyColumn);
                }
                entries.Add(new KeyValuePair<string, TemplateNode>(key, ReadValue(ref reader, bytes)));
            }
            return TemplateNode.CreateMapping(entries, line, column);
        }

        private static TemplateNode ReadArray(ref Utf8JsonReader reader, byte[] bytes, int line, int column)
        {
            List<TemplateNode> items = new List<TemplateNode>();
            while (reader.Read())
            {
                if (reader.TokenType == JsonTokenType.EndArray)
                {
                    break;
                }
                items.Add(ReadValue(ref reader, bytes));
            }
            return TemplateNode.CreateSequence(items, line, column);
        }

        private static int LineOf(byte[] bytes, long index)
        {
            int line = 1;
            long limit = index;
            if (limit > bytes.Length)
            {
                limit = bytes.Length;
            }
            for (long i = 0; i < limit; i++)
            {
                if (bytes[i] == (byte)'\n')
                {
                    line++;
                }
            }
            return line;
        }

        private static int ColumnOf(byte[] bytes, long index)
        {
            long start = index;
            while (start > 0)
            {
                if (bytes[start - 1] == (byte)'\n')
                {
                    break;
                }
                start--;
            }
            return (int)(index - start) + 1;
        }
    }
}
