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
            ArgumentNullException.ThrowIfNull(reader);

            RecordReader records = new RecordReader();
            int read = reader.Read();
            if (read == '\uFEFF')
            {
                read = reader.Read();
            }
            while (read >= 0)
            {
                records.Accept((char)read);
                read = reader.Read();
            }
            return records.Finish();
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

        private sealed class RecordReader
        {
            private readonly List<string> _cells = new List<string>();
            private readonly StringBuilder _field = new StringBuilder();
            private readonly List<CsvRow> _rows = new List<CsvRow>();
            private bool _lastWasCarriageReturn;
            private int _line = 1;
            private bool _quotedField;
            private int _rowStart = 1;
            private CsvState _state = CsvState.FieldStart;

            internal void Accept(char current)
            {
                if (_lastWasCarriageReturn)
                {
                    _lastWasCarriageReturn = false;
                    if (current == '\n')
                    {
                        return;
                    }
                }
                if (_state == CsvState.Quoted)
                {
                    ReadQuoted(current);
                    return;
                }

                switch (current)
                {
                    case ',':
                        EndField();
                        break;
                    case '\r':
                    case '\n':
                        EndRecord();
                        _lastWasCarriageReturn = current == '\r';
                        break;
                    default:
                        ReadContent(current);
                        break;
                }
            }

            internal IReadOnlyList<CsvRow> Finish()
            {
                if (_state == CsvState.Quoted)
                {
                    throw new AdGrantsCsvException(ReportType.None, string.Empty, _rowStart, "A quoted field is not closed.");
                }
                if (_quotedField || _cells.Count > 0 || _field.Length > 0)
                {
                    EndRecord();
                }
                return _rows.AsReadOnly();
            }

            private void EndField()
            {
                _cells.Add(_field.ToString());
                _field.Length = 0;
                _state = CsvState.FieldStart;
            }

            private void EndRecord()
            {
                EndField();
                if (_cells.Count > 1 || _cells[0].Length > 0 || _quotedField)
                {
                    _rows.Add(new CsvRow(_rowStart, new List<string>(_cells).AsReadOnly()));
                }
                _cells.Clear();
                _quotedField = false;
                _line++;
                _rowStart = _line;
            }

            private void ReadContent(char current)
            {
                if (_state == CsvState.QuoteInQuoted)
                {
                    if (current != '"')
                    {
                        throw new AdGrantsCsvException(ReportType.None, string.Empty, _line, "Text follows a closing quote.");
                    }
                    _field.Append(current);
                    _state = CsvState.Quoted;
                    return;
                }
                if (current == '"' && _state == CsvState.FieldStart)
                {
                    _quotedField = true;
                    _state = CsvState.Quoted;
                    return;
                }
                _field.Append(current);
                _state = CsvState.Unquoted;
            }

            private void ReadQuoted(char current)
            {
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
        }
    }
}
