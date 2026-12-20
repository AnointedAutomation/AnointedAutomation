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

            return new CsvParser(reader).ReadAll();
        }

        private sealed class CsvParser
        {
            private readonly List<string> _cells = new List<string>();
            private readonly StringBuilder _field = new StringBuilder();
            private readonly TextReader _reader;
            private readonly List<CsvRow> _rows = new List<CsvRow>();
            private bool AtInputStart = true;
            private bool LastWasCarriageReturn;
            private int Line = 1;
            private bool QuotedField;
            private bool RowHasInput;
            private int RowStart = 1;
            private CsvState State = CsvState.FieldStart;

            public CsvParser(TextReader reader)
            {
                _reader = reader;
            }

            public IReadOnlyList<CsvRow> ReadAll()
            {
                int read;
                while ((read = _reader.Read()) >= 0)
                {
                    char current = (char)read;
                    if (SkipIgnored(current))
                    {
                        continue;
                    }

                    Step(current);
                }

                if (State == CsvState.Quoted)
                {
                    throw new AdGrantsCsvException(
                        ReportType.None,
                        string.Empty,
                        RowStart,
                        "A quoted field is not closed.");
                }

                if (RowHasInput || _cells.Count > 0 || _field.Length > 0)
                {
                    EndRecord(_rows, _cells, _field, QuotedField, RowStart);
                }

                return _rows.AsReadOnly();
            }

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

            private void FinishRecord(bool carriageReturn)
            {
                EndRecord(_rows, _cells, _field, QuotedField, RowStart);
                QuotedField = false;
                RowHasInput = false;
                Line++;
                RowStart = Line;
                LastWasCarriageReturn = carriageReturn;
                State = CsvState.FieldStart;
            }

            private void HandleQuoted(char current)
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
                _field.Append(current);
            }

            private void HandleQuoteInQuoted(char current)
            {
                RowHasInput = true;
                if (current == '"')
                {
                    _field.Append('"');
                    State = CsvState.Quoted;
                    return;
                }
                if (current == ',')
                {
                    _cells.Add(_field.ToString());
                    _field.Length = 0;
                    State = CsvState.FieldStart;
                    return;
                }
                if (current == '\r' || current == '\n')
                {
                    FinishRecord(current == '\r');
                    return;
                }

                throw new AdGrantsCsvException(
                    ReportType.None,
                    string.Empty,
                    Line,
                    "Text follows a closing quote.");
            }

            private void HandleUnquoted(char current)
            {
                if (current == ',')
                {
                    RowHasInput = true;
                    _cells.Add(_field.ToString());
                    _field.Length = 0;
                    State = CsvState.FieldStart;
                    return;
                }
                if (current == '\r' || current == '\n')
                {
                    FinishRecord(current == '\r');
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
                _field.Append(current);
                State = CsvState.Unquoted;
            }

            private bool SkipIgnored(char current)
            {
                if (AtInputStart)
                {
                    AtInputStart = false;
                    if (current == '\uFEFF')
                    {
                        return true;
                    }
                }
                if (LastWasCarriageReturn)
                {
                    LastWasCarriageReturn = false;
                    if (current == '\n')
                    {
                        return true;
                    }
                }
                return false;
            }

            private void Step(char current)
            {
                if (State == CsvState.Quoted)
                {
                    HandleQuoted(current);
                    return;
                }
                if (State == CsvState.QuoteInQuoted)
                {
                    HandleQuoteInQuoted(current);
                    return;
                }
                HandleUnquoted(current);
            }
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
