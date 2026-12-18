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
        /// <summary>Finds the first repeated key in valid JSON text and returns the format error with its position.</summary>
        /// <param name="json">The whole JSON text, already parsed as valid JSON.</param>
        /// <returns>The format error naming the duplicate key and its line and column.</returns>
        /// <exception cref="InvalidOperationException">The JSON text has no repeated key.</exception>
        internal static GrantKitFormatException DuplicateKeyError(string json)
        {
            byte[] bytes = Encoding.UTF8.GetBytes(json);
            LineMap lineMap = new LineMap(bytes);
            JsonReaderOptions options = new JsonReaderOptions
            {
                CommentHandling = JsonCommentHandling.Disallow,
                AllowTrailingCommas = false,
                MaxDepth = 64,
            };
            Utf8JsonReader reader = new Utf8JsonReader(bytes, options);
            Stack<HashSet<string>> scopes = new Stack<HashSet<string>>();
            while (reader.Read())
            {
                if (reader.TokenType == JsonTokenType.StartObject)
                {
                    scopes.Push(new HashSet<string>(StringComparer.Ordinal));
                }
                else if (reader.TokenType == JsonTokenType.EndObject)
                {
                    scopes.Pop();
                }
                else if (reader.TokenType == JsonTokenType.PropertyName)
                {
                    string? key = reader.GetString();
                    if (key == null)
                    {
                        throw new GrantKitFormatException(
                            "A JSON property name must not be null.",
                            lineMap.LineOf(reader.TokenStartIndex),
                            lineMap.ColumnOf(reader.TokenStartIndex));
                    }
                    if (!scopes.Peek().Add(key))
                    {
                        return new GrantKitFormatException(
                            "Duplicate key '" + key + "' in a JSON object.",
                            lineMap.LineOf(reader.TokenStartIndex),
                            lineMap.ColumnOf(reader.TokenStartIndex));
                    }
                }
            }

            throw new InvalidOperationException("The JSON text has no repeated key.");
        }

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
            LineMap lineMap = new LineMap(bytes);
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
            TemplateNode root = ReadValue(ref reader, lineMap);
            if (reader.Read())
            {
                throw new GrantKitFormatException(
                    "A JSON template holds one value; text follows it.",
                    lineMap.LineOf(reader.TokenStartIndex),
                    lineMap.ColumnOf(reader.TokenStartIndex));
            }
            return root;
        }

        private static TemplateNode ReadArray(ref Utf8JsonReader reader, LineMap lineMap, int line, int column)
        {
            List<TemplateNode> items = new List<TemplateNode>();
            while (reader.Read())
            {
                if (reader.TokenType == JsonTokenType.EndArray)
                {
                    break;
                }
                items.Add(ReadValue(ref reader, lineMap));
            }
            return TemplateNode.CreateSequence(items, line, column);
        }

        private static TemplateNode ReadObject(ref Utf8JsonReader reader, LineMap lineMap, int line, int column)
        {
            List<KeyValuePair<string, TemplateNode>> entries = new List<KeyValuePair<string, TemplateNode>>();
            HashSet<string> keys = new HashSet<string>(StringComparer.Ordinal);
            while (reader.Read())
            {
                if (reader.TokenType == JsonTokenType.EndObject)
                {
                    break;
                }
                int keyLine = lineMap.LineOf(reader.TokenStartIndex);
                int keyColumn = lineMap.ColumnOf(reader.TokenStartIndex);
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
                entries.Add(new KeyValuePair<string, TemplateNode>(key, ReadValue(ref reader, lineMap)));
            }
            return TemplateNode.CreateMapping(entries, line, column);
        }

        private static TemplateNode ReadValue(ref Utf8JsonReader reader, LineMap lineMap)
        {
            int line = lineMap.LineOf(reader.TokenStartIndex);
            int column = lineMap.ColumnOf(reader.TokenStartIndex);
            if (reader.TokenType == JsonTokenType.StartObject)
            {
                return ReadObject(ref reader, lineMap, line, column);
            }
            if (reader.TokenType == JsonTokenType.StartArray)
            {
                return ReadArray(ref reader, lineMap, line, column);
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

        /// <summary>
        /// Holds the newline positions of one UTF-8 text, found in one pass, so a line and column cost one binary
        /// search instead of a rescan per node.
        /// </summary>
        private sealed class LineMap
        {
            private readonly int length;
            private readonly int[] newlineOffsets;

            /// <summary>Finds every newline position once.</summary>
            /// <param name="bytes">The UTF-8 text.</param>
            internal LineMap(byte[] bytes)
            {
                List<int> offsets = new List<int>();
                for (int i = 0; i < bytes.Length; i++)
                {
                    if (bytes[i] == (byte)'\n')
                    {
                        offsets.Add(i);
                    }
                }
                newlineOffsets = offsets.ToArray();
                length = bytes.Length;
            }

            /// <summary>Finds the one-based column of a byte offset, counted in bytes from the start of its line.</summary>
            /// <param name="index">The byte offset.</param>
            /// <returns>The column number.</returns>
            internal int ColumnOf(long index)
            {
                long position = Clamp(index);
                int count = CountNewlinesBefore(index);
                long lineStart = 0;
                if (count > 0)
                {
                    lineStart = (long)newlineOffsets[count - 1] + 1;
                }
                return (int)(position - lineStart) + 1;
            }

            /// <summary>Finds the one-based line of a byte offset.</summary>
            /// <param name="index">The byte offset.</param>
            /// <returns>The line number.</returns>
            internal int LineOf(long index)
            {
                return CountNewlinesBefore(index) + 1;
            }

            private long Clamp(long index)
            {
                if (index < 0)
                {
                    return 0;
                }
                if (index > length)
                {
                    return length;
                }
                return index;
            }

            private int CountNewlinesBefore(long index)
            {
                long limit = Clamp(index);
                int low = 0;
                int high = newlineOffsets.Length;
                while (low < high)
                {
                    int middle = low + ((high - low) / 2);
                    if (newlineOffsets[middle] < limit)
                    {
                        low = middle + 1;
                    }
                    else
                    {
                        high = middle;
                    }
                }
                return low;
            }
        }
    }
}
