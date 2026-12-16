// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System.Collections.Generic;
using System.Globalization;
using System.Text;
using System.Text.Json;

namespace AnointedAutomation.GrantKit.Bank
{
    /// <summary>Where one JSON property name sits in the text, so an error can name its line and column.</summary>
    internal readonly struct JsonSpot
    {
        internal JsonSpot(int line, int column)
        {
            this.line = line;
            this.column = column;
        }

        /// <summary>The one-based line of the property name.</summary>
        internal int line { get; }

        /// <summary>The one-based column of the property name.</summary>
        internal int column { get; }
    }

    /// <summary>
    /// Reads the position of every property name of a JSON text before the text is validated. <see cref="JsonElement"/>
    /// carries no position, so this small pass is what lets a format error name a line and a column.
    /// </summary>
    internal static class BankJsonPositions
    {
        /// <summary>Reads the position of every property name, keyed by its JSON path.</summary>
        /// <param name="json">The JSON text.</param>
        /// <returns>One entry per property name, for example <c>answers[2].colour</c>.</returns>
        /// <exception cref="JsonException">The text is not valid JSON.</exception>
        internal static Dictionary<string, JsonSpot> Read(string json)
        {
            Dictionary<string, JsonSpot> spots = new Dictionary<string, JsonSpot>(System.StringComparer.Ordinal);
            byte[] bytes = Encoding.UTF8.GetBytes(json);
            List<Frame> frames = new List<Frame>();
            frames.Add(new Frame("$", false));
            string pendingName = string.Empty;
            Utf8JsonReader reader = new Utf8JsonReader(
                bytes,
                new JsonReaderOptions { CommentHandling = JsonCommentHandling.Disallow, AllowTrailingCommas = false });
            while (reader.Read())
            {
                JsonTokenType token = reader.TokenType;
                if (token == JsonTokenType.PropertyName)
                {
                    string? name = reader.GetString();
                    if (name == null)
                    {
                        throw new GrantKitFormatException(
                            "A property name could not be read at " + PathOf(frames) + ".",
                            PathOf(frames),
                            LineAt(bytes, reader.TokenStartIndex),
                            ColumnAt(bytes, reader.TokenStartIndex));
                    }
                    string path = PathOf(frames) + "." + name;
                    spots[path] = new JsonSpot(LineAt(bytes, reader.TokenStartIndex), ColumnAt(bytes, reader.TokenStartIndex));
                    pendingName = name;
                }
                else if (token == JsonTokenType.StartObject || token == JsonTokenType.StartArray)
                {
                    CountElement(frames);
                    frames.Add(new Frame(pendingName, token == JsonTokenType.StartArray));
                    pendingName = string.Empty;
                }
                else if (token == JsonTokenType.EndObject || token == JsonTokenType.EndArray)
                {
                    frames.RemoveAt(frames.Count - 1);
                }
                else
                {
                    CountElement(frames);
                }
            }
            return spots;
        }

        private static void CountElement(List<Frame> frames)
        {
            Frame top = frames[frames.Count - 1];
            if (top.isArray)
            {
                top.index++;
            }
        }

        private static string PathOf(List<Frame> frames)
        {
            string path = string.Empty;
            for (int i = 0; i < frames.Count; i++)
            {
                Frame frame = frames[i];
                string segment;
                if (frame.isArray)
                {
                    segment = frame.name + "[" + frame.index.ToString(CultureInfo.InvariantCulture) + "]";
                }
                else
                {
                    segment = frame.name;
                }
                if (segment.Length == 0)
                {
                    continue;
                }
                if (path.Length == 0)
                {
                    path = segment;
                }
                else
                {
                    path = path + "." + segment;
                }
            }
            return path;
        }

        private static int LineAt(byte[] bytes, long index)
        {
            int line = 1;
            long end = index < bytes.LongLength ? index : bytes.LongLength;
            for (long i = 0; i < end; i++)
            {
                if (bytes[i] == (byte)'\n')
                {
                    line++;
                }
            }
            return line;
        }

        private static int ColumnAt(byte[] bytes, long index)
        {
            long start = 0;
            long end = index < bytes.LongLength ? index : bytes.LongLength;
            for (long i = 0; i < end; i++)
            {
                if (bytes[i] == (byte)'\n')
                {
                    start = i + 1;
                }
            }
            return (int)(end - start) + 1;
        }

        private sealed class Frame
        {
            internal Frame(string name, bool isArray)
            {
                this.name = name;
                this.isArray = isArray;
                index = isArray ? -1 : 0;
            }

            internal string name;
            internal bool isArray;
            internal int index;
        }
    }
}
