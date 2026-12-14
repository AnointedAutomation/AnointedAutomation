// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

namespace AnointedAutomation.AdGrantsCompliance.Import
{
    /// <summary>
    /// Reads CSV text as RFC 4180 describes it, in one pass over the stream: a field may be quoted, may hold a comma, a
    /// CRLF or an LF, and may hold a doubled quote for one quote. CRLF and LF both end a record, a UTF-8 byte order mark
    /// is skipped, and a blank line is dropped. A quote that is never closed, or text after a closing quote, is an
    /// <see cref="AdGrantsCsvException"/> that names the starting line.
    /// </summary>
    public static class CsvReader
    {
        /// <summary>Reads CSV text into rows.</summary>
        /// <param name="reader">The text to read. Not null.</param>
        /// <returns>The rows, each with its 1-based starting line and its cells.</returns>
        /// <exception cref="ArgumentNullException">The reader is null.</exception>
        /// <exception cref="AdGrantsCsvException">A quoted field is never closed, or text follows a closing quote.</exception>
        public static IReadOnlyList<CsvRow> Parse(TextReader reader)
        {
            if (reader == null)
            {
                throw new ArgumentNullException(nameof(reader));
            }

            List<CsvRow> rows = new List<CsvRow>();
            List<string> cells = new List<string>();
            StringBuilder field = new StringBuilder();
            CsvState state = CsvState.FieldStart;
            bool quotedField = false;
            bool rowHasInput = false;
            bool lastWasCarriageReturn = false;
            bool atInputStart = true;
            int line = 1;
            int rowStart = 1;

            int read;
            while ((read = reader.Read()) >= 0)
            {
                char current = (char)read;
                if (atInputStart)
                {
                    atInputStart = false;
                    if (current == '\uFEFF')
                    {
                        continue;
                    }
                }

                if (lastWasCarriageReturn)
                {
                    lastWasCarriageReturn = false;
                    if (current == '\n')
                    {
                        continue;
                    }
                }

                if (state == CsvState.Quoted)
                {
                    rowHasInput = true;
                    if (current == '"')
                    {
                        state = CsvState.QuoteInQuoted;
                        continue;
                    }
                    if (current == '\n')
                    {
                        line++;
                    }
                    field.Append(current);
                    continue;
                }

                if (state == CsvState.QuoteInQuoted)
                {
                    rowHasInput = true;
                    if (current == '"')
                    {
                        field.Append('"');
                        state = CsvState.Quoted;
                        continue;
                    }
                    if (current == ',')
                    {
                        cells.Add(field.ToString());
                        field.Length = 0;
                        state = CsvState.FieldStart;
                        continue;
                    }
                    if (current == '\r' || current == '\n')
                    {
                        EndRecord(rows, cells, field, quotedField, rowStart);
                        quotedField = false;
                        rowHasInput = false;
                        line++;
                        rowStart = line;
                        lastWasCarriageReturn = current == '\r';
                        state = CsvState.FieldStart;
                        continue;
                    }

                    throw new AdGrantsCsvException(
                        ReportType.None,
                        string.Empty,
                        line,
                        "Text follows a closing quote.");
                }

                if (current == ',')
                {
                    rowHasInput = true;
                    cells.Add(field.ToString());
                    field.Length = 0;
                    state = CsvState.FieldStart;
                    continue;
                }

                if (current == '\r' || current == '\n')
                {
                    EndRecord(rows, cells, field, quotedField, rowStart);
                    quotedField = false;
                    rowHasInput = false;
                    line++;
                    rowStart = line;
                    lastWasCarriageReturn = current == '\r';
                    state = CsvState.FieldStart;
                    continue;
                }

                if (current == '"' && state == CsvState.FieldStart)
                {
                    rowHasInput = true;
                    quotedField = true;
                    state = CsvState.Quoted;
                    continue;
                }

                rowHasInput = true;
                field.Append(current);
                state = CsvState.Unquoted;
            }

            if (state == CsvState.Quoted)
            {
                throw new AdGrantsCsvException(
                    ReportType.None,
                    string.Empty,
                    rowStart,
                    "A quoted field is not closed.");
            }

            if (rowHasInput || cells.Count > 0 || field.Length > 0)
            {
                EndRecord(rows, cells, field, quotedField, rowStart);
            }

            return rows.AsReadOnly();
        }

        /// <summary>Ends the current record, adds it to the rows, and drops a blank line.</summary>
        /// <param name="rows">The rows read so far.</param>
        /// <param name="cells">The cells of the current record.</param>
        /// <param name="field">The field being read.</param>
        /// <param name="quotedField">True when a field of the record was quoted.</param>
        /// <param name="rowStart">The 1-based line the record started on.</param>
        private static void EndRecord(
            List<CsvRow> rows,
            List<string> cells,
            StringBuilder field,
            bool quotedField,
            int rowStart)
        {
            cells.Add(field.ToString());
            field.Length = 0;
            if (cells.Count == 1 && cells[0].Length == 0 && !quotedField)
            {
                cells.Clear();
                return;
            }

            rows.Add(new CsvRow(rowStart, new List<string>(cells).AsReadOnly()));
            cells.Clear();
        }

        /// <summary>Where the reader is inside the record.</summary>
        private enum CsvState
        {
            /// <summary>At the first character of a field.</summary>
            FieldStart,

            /// <summary>Inside a field that is not quoted.</summary>
            Unquoted,

            /// <summary>Inside a quoted field.</summary>
            Quoted,

            /// <summary>Just read a quote inside a quoted field, which may double the quote or close the field.</summary>
            QuoteInQuoted
        }
    }
}
