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
    /// <see cref="AdGrantsCsvException" /> that names the starting line.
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

            Parser parser = new Parser();
            int read;
            while ((read = reader.Read()) >= 0)
            {
                parser.Feed((char)read);
            }

            parser.Finish();
            return parser.Rows.AsReadOnly();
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

        /// <summary>Holds the state of one parse.</summary>
        private sealed class Parser
        {
            public bool AtInputStart { get; set; } = true;

            public List<string> Cells { get; } = new List<string>();

            public StringBuilder Field { get; } = new StringBuilder();

            public bool LastWasCarriageReturn { get; set; }

            public int Line { get; set; } = 1;

            public bool QuotedField { get; set; }

            public bool RowHasInput { get; set; }

            public List<CsvRow> Rows { get; } = new List<CsvRow>();

            public int RowStart { get; set; } = 1;

            public CsvState State { get; set; } = CsvState.FieldStart;

            public void Feed(char current)
            {
                if (AtInputStart)
                {
                    AtInputStart = false;
                    if (current == '\uFEFF')
                    {
                        return;
                    }
                }

                if (LastWasCarriageReturn)
                {
                    LastWasCarriageReturn = false;
                    if (current == '\n')
                    {
                        return;
                    }
                }

                if (State == CsvState.Quoted)
                {
                    FeedQuoted(current);
                    return;
                }

                if (State == CsvState.QuoteInQuoted)
                {
                    FeedQuoteInQuoted(current);
                    return;
                }

                FeedUnquoted(current);
            }

            public void Finish()
            {
                if (State == CsvState.Quoted)
                {
                    throw new AdGrantsCsvException(
                        ReportType.None,
                        string.Empty,
                        RowStart,
                        "A quoted field is not closed.");
                }

                if (RowHasInput || Cells.Count > 0 || Field.Length > 0)
                {
                    EndRecord();
                }
            }

            private void EndRecord()
            {
                Cells.Add(Field.ToString());
                Field.Length = 0;
                if (Cells.Count == 1 && Cells[0].Length == 0 && !QuotedField)
                {
                    Cells.Clear();
                    return;
                }

                Rows.Add(new CsvRow(RowStart, new List<string>(Cells).AsReadOnly()));
                Cells.Clear();
            }

            private void FeedQuoted(char current)
            {
                RowHasInput = true;
                if (current == '"')
                {
                    State = CsvState.QuoteInQuoted;
                    return;
                }

                if (current == '\n')
                {
                    Line++;
                }

                Field.Append(current);
            }

            private void FeedQuoteInQuoted(char current)
            {
                RowHasInput = true;
                if (current == '"')
                {
                    Field.Append('"');
                    State = CsvState.Quoted;
                    return;
                }

                if (current == ',')
                {
                    Cells.Add(Field.ToString());
                    Field.Length = 0;
                    State = CsvState.FieldStart;
                    return;
                }

                if (current == '\r' || current == '\n')
                {
                    EndRecord();
                    QuotedField = false;
                    RowHasInput = false;
                    Line++;
                    RowStart = Line;
                    LastWasCarriageReturn = current == '\r';
                    State = CsvState.FieldStart;
                    return;
                }

                throw new AdGrantsCsvException(
                    ReportType.None,
                    string.Empty,
                    Line,
                    "Text follows a closing quote.");
            }

            private void FeedUnquoted(char current)
            {
                if (current == ',')
                {
                    RowHasInput = true;
                    Cells.Add(Field.ToString());
                    Field.Length = 0;
                    State = CsvState.FieldStart;
                    return;
                }

                if (current == '\r' || current == '\n')
                {
                    EndRecord();
                    QuotedField = false;
                    RowHasInput = false;
                    Line++;
                    RowStart = Line;
                    LastWasCarriageReturn = current == '\r';
                    State = CsvState.FieldStart;
                    return;
                }

                if (current == '"' && State == CsvState.FieldStart)
                {
                    RowHasInput = true;
                    QuotedField = true;
                    State = CsvState.Quoted;
                    return;
                }

                RowHasInput = true;
                Field.Append(current);
                State = CsvState.Unquoted;
            }

        }
    }
}