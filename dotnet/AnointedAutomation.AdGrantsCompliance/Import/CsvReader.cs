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

            CsvParser parser = new CsvParser();
            int read;
            while ((read = reader.Read()) >= 0)
            {
                parser.Process((char)read);
            }

            return parser.Finish();
        }

        /// <summary>Holds the reader state while one stream is parsed.</summary>
        private sealed class CsvParser
        {
            private readonly List<string> _cells = new List<string>();

            private readonly StringBuilder _field = new StringBuilder();

            private readonly List<CsvRow> _rows = new List<CsvRow>();

            private bool _atInputStart = true;

            private bool _lastWasCarriageReturn;

            private int _line = 1;

            private bool _quotedField;

            private bool _rowHasInput;

            private int _rowStart = 1;

            private CsvState _state = CsvState.FieldStart;

            /// <summary>Finishes the current line after a carriage return or line feed.</summary>
            /// <param name="current">The line-ending character that was read.</param>
            internal void EndLine(char current)
            {
                EndRecord();
                _quotedField = false;
                _rowHasInput = false;
                _line++;
                _rowStart = _line;
                _lastWasCarriageReturn = current == '\r';
                _state = CsvState.FieldStart;
            }

            /// <summary>Ends the current record, adds it to the rows, and drops a blank line.</summary>
            internal void EndRecord()
            {
                _cells.Add(_field.ToString());
                _field.Length = 0;
                if (_cells.Count == 1 && _cells[0].Length == 0 && !_quotedField)
                {
                    _cells.Clear();
                    return;
                }

                _rows.Add(new CsvRow(_rowStart, new List<string>(_cells).AsReadOnly()));
                _cells.Clear();
            }

            /// <summary>Finishes parsing and rejects a quoted field that is still open.</summary>
            /// <returns>The rows read so far.</returns>
            /// <exception cref="AdGrantsCsvException">A quoted field is not closed.</exception>
            internal IReadOnlyList<CsvRow> Finish()
            {
                if (_state == CsvState.Quoted)
                {
                    throw new AdGrantsCsvException(
                        ReportType.None,
                        string.Empty,
                        _rowStart,
                        "A quoted field is not closed.");
                }

                if (_rowHasInput || _cells.Count > 0 || _field.Length > 0)
                {
                    EndRecord();
                }

                return _rows.AsReadOnly();
            }

            /// <summary>Consumes one character of input.</summary>
            /// <param name="current">The character that was read.</param>
            internal void Process(char current)
            {
                if (SkipIgnoredPrefix(current))
                {
                    return;
                }

                if (_state == CsvState.Quoted)
                {
                    ProcessQuoted(current);
                    return;
                }
                if (_state == CsvState.QuoteInQuoted)
                {
                    ProcessQuoteInQuoted(current);
                    return;
                }

                ProcessUnquoted(current);
            }

            /// <summary>Consumes a character inside a quoted field.</summary>
            /// <param name="current">The character that was read.</param>
            internal void ProcessQuoted(char current)
            {
                _rowHasInput = true;
                if (current == '"')
                {
                    _state = CsvState.QuoteInQuoted;
                    return;
                }
                if (current == '\n')
                {
                    _line++;
                }
                _field.Append(current);
            }

            /// <summary>Consumes a character just after a quote inside a quoted field.</summary>
            /// <param name="current">The character that was read.</param>
            /// <exception cref="AdGrantsCsvException">Text follows a closing quote.</exception>
            internal void ProcessQuoteInQuoted(char current)
            {
                _rowHasInput = true;
                if (current == '"')
                {
                    _field.Append('"');
                    _state = CsvState.Quoted;
                    return;
                }
                if (current == ',')
                {
                    _cells.Add(_field.ToString());
                    _field.Length = 0;
                    _state = CsvState.FieldStart;
                    return;
                }
                if (current == '\r' || current == '\n')
                {
                    EndLine(current);
                    return;
                }

                throw new AdGrantsCsvException(
                    ReportType.None,
                    string.Empty,
                    _line,
                    "Text follows a closing quote.");
            }

            /// <summary>Consumes a character outside a quoted field.</summary>
            /// <param name="current">The character that was read.</param>
            internal void ProcessUnquoted(char current)
            {
                if (current == ',')
                {
                    _rowHasInput = true;
                    _cells.Add(_field.ToString());
                    _field.Length = 0;
                    _state = CsvState.FieldStart;
                    return;
                }
                if (current == '\r' || current == '\n')
                {
                    EndLine(current);
                    return;
                }
                if (current == '"' && _state == CsvState.FieldStart)
                {
                    _rowHasInput = true;
                    _quotedField = true;
                    _state = CsvState.Quoted;
                    return;
                }

                _rowHasInput = true;
                _field.Append(current);
                _state = CsvState.Unquoted;
            }

            /// <summary>Skips the byte order mark at the start and the LF after a CR.</summary>
            /// <param name="current">The character that was read.</param>
            /// <returns>True when the character must not be processed further.</returns>
            private bool SkipIgnoredPrefix(char current)
            {
                if (_atInputStart)
                {
                    _atInputStart = false;
                    if (current == '\uFEFF')
                    {
                        return true;
                    }
                }

                if (_lastWasCarriageReturn)
                {
                    _lastWasCarriageReturn = false;
                    if (current == '\n')
                    {
                        return true;
                    }
                }

                return false;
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
