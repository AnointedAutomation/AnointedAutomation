// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace AnointedAutomation.GrantKit.Templates
{
    /// <summary>
    /// Reads the documented YAML subset into a <see cref="TemplateNode"/> tree, with a line and column on every node.
    /// The subset is: block mappings, block sequences, plain, single-quoted and double-quoted scalars, literal (|) and
    /// folded (&gt;) block strings, and # comments. Everything else is rejected with a positioned error.
    /// </summary>
    internal static class YamlSubsetReader
    {
        /// <summary>Reads one YAML document.</summary>
        /// <param name="yaml">The whole YAML text. Not blank.</param>
        /// <returns>The root node.</returns>
        /// <exception cref="GrantKitFormatException">
        /// The text is outside the subset, a mapping repeats a key, or the indentation does not fit.
        /// </exception>
        internal static TemplateNode Read(string yaml)
        {
            ArgumentNullException.ThrowIfNull(yaml);
            string[] rawLines = yaml.Replace("\r\n", "\n").Replace('\r', '\n').Split('\n');
            List<YamlLine> lines = new List<YamlLine>(rawLines.Length);
            for (int i = 0; i < rawLines.Length; i++)
            {
                lines.Add(Prepare(rawLines[i], i + 1));
            }

            int index = NextContent(lines, 0);
            if (index < 0)
            {
                throw new GrantKitFormatException("The YAML template holds no content.", 1, 1);
            }
            if (string.Equals(lines[index].Content, "...", StringComparison.Ordinal))
            {
                throw Fail(lines[index], "A YAML template does not use the '...' end marker.");
            }
            if (string.Equals(lines[index].Content, "---", StringComparison.Ordinal))
            {
                index = NextContent(lines, index + 1);
                if (index < 0)
                {
                    throw new GrantKitFormatException("The YAML template holds no content.", 1, 1);
                }
            }
            ValidateMarkers(lines, index);

            int start = index;
            TemplateNode root = ParseBlock(lines, ref index, lines[start].indent);
            int rest = NextContent(lines, index);
            if (rest >= 0)
            {
                throw Fail(lines[rest], "This line does not belong to any block; check the indentation.");
            }
            return root;
        }

        private static void AppendEscape(StringBuilder builder, char escaped, YamlLine line, int column)
        {
            if (escaped == '"')
            {
                builder.Append('"');
            }
            else if (escaped == '\\')
            {
                builder.Append('\\');
            }
            else if (escaped == 'n')
            {
                builder.Append('\n');
            }
            else
            {
                throw new GrantKitFormatException(
                    "An escape '\\" + escaped + "' is not supported in the YAML subset.",
                    line.number,
                    column);
            }
        }

        private static int BlockIndent(List<YamlLine> lines, int start, int parentIndent, YamlLine header)
        {
            int contentIndent = -1;
            for (int i = start; i < lines.Count; i++)
            {
                YamlLine candidate = lines[i];
                if (candidate.Text.Trim().Length == 0)
                {
                    continue;
                }
                if (candidate.indent <= parentIndent)
                {
                    break;
                }
                contentIndent = candidate.indent;
                break;
            }
            if (contentIndent < 0)
            {
                throw Fail(header, "A block string needs indented content.");
            }
            return contentIndent;
        }

        private static void CheckUnsupported(string value, YamlLine line, int column)
        {
            if (value.Length == 0)
            {
                return;
            }
            char first = value[0];
            if (first == '&')
            {
                throw new GrantKitFormatException(
                    "An anchor ('&') is not supported in the YAML subset.",
                    line.number,
                    column);
            }
            if (first == '*')
            {
                throw new GrantKitFormatException(
                    "An alias ('*') is not supported in the YAML subset.",
                    line.number,
                    column);
            }
            if (first == '!')
            {
                throw new GrantKitFormatException(
                    "A tag ('!') is not supported in the YAML subset.",
                    line.number,
                    column);
            }
            if (first == '{' || first == '[')
            {
                throw new GrantKitFormatException(
                    "Flow style ('{' or '[') is not supported in the YAML subset.",
                    line.number,
                    column);
            }
        }

        private static GrantKitFormatException Fail(YamlLine line, string message)
        {
            return new GrantKitFormatException(message, line.number, line.indent + 1);
        }

        private static int FindSeparator(string content)
        {
            for (int i = 0; i < content.Length; i++)
            {
                if (content[i] != ':')
                {
                    continue;
                }
                if (i + 1 == content.Length || content[i + 1] == ' ')
                {
                    return i;
                }
            }
            return -1;
        }

        private static string FoldLines(List<string> parts)
        {
            StringBuilder builder = new StringBuilder();
            for (int i = 0; i < parts.Count; i++)
            {
                string part = parts[i];
                if (part.Length == 0)
                {
                    builder.Append('\n');
                    continue;
                }
                if (builder.Length > 0 && builder[builder.Length - 1] != '\n')
                {
                    builder.Append(' ');
                }
                builder.Append(part);
            }
            return builder.ToString();
        }

        private static bool IsBlockString(string value, YamlLine line, int column)
        {
            if (string.Equals(value, "|", StringComparison.Ordinal))
            {
                return true;
            }
            if (string.Equals(value, ">", StringComparison.Ordinal))
            {
                return true;
            }
            if (value.StartsWith("|", StringComparison.Ordinal) || value.StartsWith(">", StringComparison.Ordinal))
            {
                throw new GrantKitFormatException(
                    "A block string takes '|' or '>' with no modifier.",
                    line.number,
                    column);
            }
            return false;
        }

        private static bool IsItem(string content)
        {
            return string.Equals(content, "-", StringComparison.Ordinal)
                || content.StartsWith("- ", StringComparison.Ordinal);
        }

        private static int NextContent(List<YamlLine> lines, int from)
        {
            for (int i = from; i < lines.Count; i++)
            {
                if (lines[i].hasContent)
                {
                    return i;
                }
            }
            return -1;
        }

        private static TemplateNode ParseBlock(List<YamlLine> lines, ref int index, int indent)
        {
            if (lines[index].indent != indent)
            {
                throw Fail(lines[index], "This line is not at the indentation its parent expects.");
            }
            if (IsItem(lines[index].Content))
            {
                return ParseSequence(lines, ref index, indent);
            }
            return ParseMapping(lines, ref index, indent);
        }

        private static TemplateNode ParseMapping(List<YamlLine> lines, ref int index, int indent)
        {
            int startLine = lines[index].number;
            int startColumn = indent + 1;
            List<KeyValuePair<string, TemplateNode>> entries = new List<KeyValuePair<string, TemplateNode>>();
            HashSet<string> keys = new HashSet<string>(StringComparer.Ordinal);
            while (index < lines.Count)
            {
                YamlLine line = lines[index];
                if (!line.hasContent)
                {
                    index++;
                    continue;
                }
                if (line.indent < indent)
                {
                    break;
                }
                if (line.indent > indent)
                {
                    throw Fail(line, "This line is indented more than the mapping it belongs to.");
                }
                if (IsItem(line.Content))
                {
                    throw Fail(line, "A mapping cannot hold a sequence item at the same indentation.");
                }
                (string key, int separator) = ReadKey(line, keys);
                TemplateNode value = ReadMappingValue(lines, ref index, indent, line, separator);
                entries.Add(new KeyValuePair<string, TemplateNode>(key, value));
            }
            return TemplateNode.CreateMapping(entries, startLine, startColumn);
        }

        private static TemplateNode ParseSequence(List<YamlLine> lines, ref int index, int indent)
        {
            int startLine = lines[index].number;
            int startColumn = indent + 1;
            List<TemplateNode> items = new List<TemplateNode>();
            while (index < lines.Count)
            {
                YamlLine line = lines[index];
                if (!line.hasContent)
                {
                    index++;
                    continue;
                }
                if (line.indent < indent)
                {
                    break;
                }
                if (line.indent > indent)
                {
                    throw Fail(line, "This line is indented more than the sequence it belongs to.");
                }
                if (!IsItem(line.Content))
                {
                    break;
                }
                items.Add(ReadSequenceItem(lines, ref index, indent, line));
            }
            return TemplateNode.CreateSequence(items, startLine, startColumn);
        }

        private static YamlLine Prepare(string raw, int number)
        {
            string text = raw.TrimEnd(' ', '\t');
            int indent = 0;
            while (indent < text.Length && text[indent] == ' ')
            {
                indent++;
            }
            if (indent < text.Length && text[indent] == '\t')
            {
                throw new GrantKitFormatException(
                    "A tab cannot indent a YAML line; use spaces.",
                    number,
                    indent + 1);
            }
            if (indent % 2 != 0)
            {
                throw new GrantKitFormatException(
                    "A YAML line must be indented by a multiple of 2 spaces, not "
                    + indent.ToString(CultureInfo.InvariantCulture) + ".",
                    number,
                    indent + 1);
            }
            string content = StripComment(text, indent);
            bool hasContent = content.Length > 0;
            return new YamlLine(text, indent, number, content, hasContent);
        }

        private static TemplateNode ReadBlockString(
            List<YamlLine> lines,
            ref int index,
            string style,
            int parentIndent,
            YamlLine header)
        {
            int start = index + 1;
            int contentIndent = BlockIndent(lines, start, parentIndent, header);

            List<string> parts = new List<string>();
            int cursor = start;
            while (cursor < lines.Count)
            {
                YamlLine line = lines[cursor];
                bool blank = line.Text.Trim().Length == 0;
                if (!blank && line.indent < contentIndent)
                {
                    break;
                }
                if (blank)
                {
                    parts.Add(string.Empty);
                }
                else if (line.Text.Length > contentIndent)
                {
                    parts.Add(line.Text.Substring(contentIndent));
                }
                else
                {
                    parts.Add(string.Empty);
                }
                cursor++;
            }
            while (parts.Count > 0)
            {
                if (parts[parts.Count - 1].Length > 0)
                {
                    break;
                }
                parts.RemoveAt(parts.Count - 1);
            }

            string text = string.Equals(style, "|", StringComparison.Ordinal) ? string.Join("\n", parts) : FoldLines(parts);
            index = cursor;
            return TemplateNode.CreateScalar(text, header.number, header.indent + 1);
        }

        private static string ReadDoubleQuoted(string value, YamlLine line, int column)
        {
            StringBuilder builder = new StringBuilder();
            int i = 1;
            while (i < value.Length)
            {
                char current = value[i];
                if (current == '"')
                {
                    if (i != value.Length - 1)
                    {
                        throw new GrantKitFormatException(
                            "Text follows a double-quoted value.",
                            line.number,
                            column + i + 1);
                    }
                    return builder.ToString();
                }
                if (current == '\\')
                {
                    if (i + 1 >= value.Length)
                    {
                        break;
                    }
                    AppendEscape(builder, value[i + 1], line, column + i);
                    i += 2;
                    continue;
                }
                builder.Append(current);
                i++;
            }
            throw new GrantKitFormatException("A double-quoted value is not closed.", line.number, column);
        }

        private static (string Key, int Separator) ReadKey(YamlLine line, HashSet<string> keys)
        {
            int separator = FindSeparator(line.Content);
            if (separator < 0)
            {
                throw Fail(line, "A mapping line must be 'key: value'.");
            }
            string key = line.Content.Substring(0, separator).Trim();
            if (key.Length == 0)
            {
                throw Fail(line, "A mapping key must not be blank.");
            }
            if (key.StartsWith("?", StringComparison.Ordinal))
            {
                throw Fail(line, "A complex key ('?') is not supported in the YAML subset.");
            }
            if (string.Equals(key, "<<", StringComparison.Ordinal))
            {
                throw Fail(line, "A merge key ('<<') is not supported in the YAML subset.");
            }
            if (!keys.Add(key))
            {
                throw Fail(line, "Duplicate key '" + key + "' in a YAML mapping.");
            }
            return (key, separator);
        }

        private static TemplateNode ReadMappingValue(List<YamlLine> lines, ref int index, int indent, YamlLine line, int separator)
        {
            string rest = line.Content.Substring(separator + 1).Trim();
            int valueColumn = indent + separator + 2;
            TemplateNode value;
            if (rest.Length == 0)
            {
                int next = NextContent(lines, index + 1);
                if (next < 0 || lines[next].indent <= indent)
                {
                    value = TemplateNode.CreateScalar(null, line.number, valueColumn);
                    index++;
                }
                else
                {
                    index = next;
                    value = ParseBlock(lines, ref index, lines[next].indent);
                }
            }
            else if (IsBlockString(rest, line, valueColumn))
            {
                value = ReadBlockString(lines, ref index, rest, indent, line);
            }
            else
            {
                CheckUnsupported(rest, line, valueColumn);
                value = ScalarNode(rest, line, valueColumn);
                index++;
            }
            return value;
        }

        private static TemplateNode ReadSequenceItem(List<YamlLine> lines, ref int index, int indent, YamlLine line)
        {
            string rest = line.Content.Substring(1).Trim();
            if (rest.Length == 0)
            {
                int next = NextContent(lines, index + 1);
                if (next < 0 || lines[next].indent <= indent)
                {
                    throw Fail(line, "A sequence item needs a value.");
                }
                index = next;
                return ParseBlock(lines, ref index, lines[next].indent);
            }
            CheckUnsupported(rest, line, indent + 2);
            if (IsBlockString(rest, line, indent + 2))
            {
                return ReadBlockString(lines, ref index, rest, indent, line);
            }
            if (FindSeparator(rest) < 0)
            {
                TemplateNode scalar = ScalarNode(rest, line, indent + 2);
                index++;
                return scalar;
            }
            line.SetContent(rest, indent + 2);
            return ParseMapping(lines, ref index, indent + 2);
        }

        private static TemplateNode ScalarNode(string value, YamlLine line, int column)
        {
            if (value.Length == 0)
            {
                return TemplateNode.CreateScalar(null, line.number, column);
            }
            char first = value[0];
            if (first == '"')
            {
                return TemplateNode.CreateScalar(ReadDoubleQuoted(value, line, column), line.number, column);
            }
            if (first == '\'')
            {
                if (value.Length < 2 || value[value.Length - 1] != '\'')
                {
                    throw new GrantKitFormatException("A single-quoted value is not closed.", line.number, column);
                }
                string inner = value.Substring(1, value.Length - 2).Replace("''", "'");
                return TemplateNode.CreateScalar(inner, line.number, column);
            }
            return TemplateNode.CreateScalar(value, line.number, column);
        }

        private static int SkipQuoted(string text, int index, char quote)
        {
            while (index < text.Length)
            {
                char current = text[index++];
                if (current == '\\' && quote == '"')
                {
                    index++;
                }
                else if (current == quote)
                {
                    break;
                }
            }
            return index;
        }

        private static string StripComment(string text, int start)
        {
            int i = start;
            while (i < text.Length)
            {
                char current = text[i];
                if (current == '\'' || current == '"')
                {
                    i = SkipQuoted(text, i + 1, current);
                    continue;
                }
                if (current == '#' && (i == start || text[i - 1] == ' ' || text[i - 1] == '\t'))
                {
                    return text.Substring(start, i - start).TrimEnd();
                }
                i++;
            }
            return text.Substring(start).TrimEnd();
        }

        private static void ValidateMarkers(List<YamlLine> lines, int index)
        {
            for (int i = index + 1; i < lines.Count; i++)
            {
                if (!lines[i].hasContent)
                {
                    continue;
                }
                if (string.Equals(lines[i].Content, "---", StringComparison.Ordinal)
                    || string.Equals(lines[i].Content, "...", StringComparison.Ordinal))
                {
                    throw Fail(lines[i], "A YAML template holds one document, so '---' and '...' are not allowed here.");
                }
            }
        }

        /// <summary>One line of the document, with its indentation and its comment-free content.</summary>
        private sealed class YamlLine
        {
            internal YamlLine(string text, int indent, int number, string content, bool hasContent)
            {
                Text = text;
                this.indent = indent;
                this.number = number;
                Content = content;
                this.hasContent = hasContent;
            }

            /// <summary>The line after the indentation, with the comment removed.</summary>
            internal string Content { get; private set; }

            /// <summary>True when <see cref="Content"/> is not empty.</summary>
            internal bool hasContent { get; }

            /// <summary>The number of leading spaces.</summary>
            internal int indent { get; private set; }

            /// <summary>The 1-based line number.</summary>
            internal int number { get; }

            /// <summary>The raw line, with trailing whitespace removed.</summary>
            internal string Text { get; }

            /// <summary>Replaces the line with the rest of a sequence item that starts a block.</summary>
            /// <param name="content">The new content.</param>
            /// <param name="newIndent">The new indentation.</param>
            internal void SetContent(string content, int newIndent)
            {
                Content = content;
                indent = newIndent;
            }
        }
    }
}
