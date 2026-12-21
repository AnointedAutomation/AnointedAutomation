// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;

namespace AnointedAutomation.AdGrantsCompliance
{
    /// <summary>
    /// Reads one Google Ads CSV export into rows of text fields. One record is one line; a field may be quoted and may
    /// hold a comma or a doubled quote. CRLF and LF both end a line, a UTF-8 byte order mark is skipped, and a blank
    /// line is ignored. A quote that is not closed, or text after a closing quote, is a
    /// <see cref="AdGrantsFormatException"/> that names the export and the line.
    /// </summary>
    internal static class CsvTable
    {
        /// <summary>Reads a CSV export into rows.</summary>
        /// <param name="csv">The file text. Not null.</param>
        /// <param name="export">The export name used in an error message. Not null or blank.</param>
        /// <returns>The rows, each with its 1-based line and its fields.</returns>
        /// <exception cref="ArgumentNullException">The text is null.</exception>
        /// <exception cref="AdGrantsFormatException">A record is malformed or the text holds no header row.</exception>
        internal static IReadOnlyList<CsvRow> Read(string csv, string export)
        {
            if (csv == null)
            {
                throw new ArgumentNullException(nameof(csv));
            }

            List<CsvRow> rows = new List<CsvRow>();
            string text = csv;
            if (text.Length > 0 && text[0] == '\uFEFF')
            {
                text = text.Substring(1);
            }

            string[] lines = text.Split('\n');
            for (int i = 0; i < lines.Length; i++)
            {
                string line = lines[i];
                if (line.EndsWith("\r", StringComparison.Ordinal))
                {
                    line = line.Substring(0, line.Length - 1);
                }
                if (line.Length == 0)
                {
                    continue;
                }
                rows.Add(new CsvRow(i + 1, ReadFields(line, export, i + 1)));
            }

            if (rows.Count == 0)
            {
                throw new AdGrantsFormatException("The export is empty.", export, 1);
            }

            return rows;
        }

        /// <summary>Reads the fields of one line.</summary>
        /// <param name="line">The line text. Not null.</param>
        /// <param name="export">The export name used in an error message.</param>
        /// <param name="lineNumber">The 1-based line number used in an error message.</param>
        /// <returns>The fields, in order.</returns>
        /// <exception cref="AdGrantsFormatException">A quote is not closed, or text follows a closing quote.</exception>
        private static List<string> ReadFields(string line, string export, int lineNumber)
        {
            List<string> fields = new List<string>();
            int index = 0;
            while (true)
            {
                if (index < line.Length && line[index] == '"')
                {
                    index = ReadQuotedField(line, export, lineNumber, index, fields);
                }
                else if (!ReadUnquotedField(line, fields, ref index))
                {
                    return fields;
                }

                if (index >= line.Length)
                {
                    return fields;
                }
                index++;
                if (index == line.Length)
                {
                    fields.Add(string.Empty);
                    return fields;
                }
            }
        }

        private static int ReadQuotedField(string line, string export, int lineNumber, int index, List<string> fields)
        {
            index++;
            System.Text.StringBuilder builder = new System.Text.StringBuilder();
            while (true)
            {
                if (index >= line.Length)
                {
                    throw new AdGrantsFormatException("A quoted field is not closed.", export, lineNumber);
                }
                char current = line[index];
                if (current == '"')
                {
                    if (index + 1 < line.Length && line[index + 1] == '"')
                    {
                        builder.Append('"');
                        index += 2;
                        continue;
                    }
                    index++;
                    break;
                }
                builder.Append(current);
                index++;
            }
            if (index < line.Length && line[index] != ',')
            {
                throw new AdGrantsFormatException("Text follows a closing quote.", export, lineNumber);
            }
            fields.Add(builder.ToString());
            return index;
        }

        private static bool ReadUnquotedField(string line, List<string> fields, ref int index)
        {
            int comma = line.IndexOf(',', index);
            if (comma < 0)
            {
                fields.Add(line.Substring(index));
                return false;
            }
            fields.Add(line.Substring(index, comma - index));
            index = comma;
            return true;
        }
    }

    /// <summary>One record of an export: its 1-based line and its fields.</summary>
    internal sealed class CsvRow
    {
        /// <summary>Creates a row.</summary>
        /// <param name="line">The 1-based line in the file.</param>
        /// <param name="fields">The fields, in order.</param>
        internal CsvRow(int line, IReadOnlyList<string> fields)
        {
            this.line = line;
            this.Fields = fields;
        }

        /// <summary>The fields, in order.</summary>
        internal IReadOnlyList<string> Fields { get; }

        /// <summary>The 1-based line in the file.</summary>
        internal int line { get; }
    }
}
