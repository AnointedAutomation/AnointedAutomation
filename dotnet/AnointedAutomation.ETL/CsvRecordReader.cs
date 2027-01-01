// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Runtime.CompilerServices;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

using AnointedAutomation.ETL; // FieldValue, FieldValueKind

namespace AnointedAutomation.ETL
{
    /// <summary>A streaming RFC 4180 record reader over a text stream.</summary>
    public static class CsvRecordReader
    {
        /// <summary>Reads every record from <paramref name="reader"/>, including the header record as the first record.</summary>
        /// <param name="reader">The text to read. Not null.</param>
        /// <param name="options">The parsing options. Default RFC 4180 options.</param>
        /// <returns>The records, each with its logical row, physical line and cells in column order.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="reader"/> is null.</exception>
        /// <exception cref="CsvException">A quoted field is never closed, text follows a closing quote, or a row's cell count
        /// does not match <see cref="CsvOptions.ExpectedCellCount"/> when it is set.</exception>
        public static IEnumerable<CsvRecord> Read(TextReader reader, CsvOptions? options = null)
        {
            ArgumentNullException.ThrowIfNull(reader);
            return ReadIterator(reader, ResolveOptions(options));
        }

        /// <summary>Reads every record from <paramref name="reader"/> into a list.</summary>
        /// <param name="reader">The text to read. Not null.</param>
        /// <param name="options">The parsing options. Default RFC 4180 options.</param>
        /// <returns>The records, including the header record as the first record.</returns>
        public static IReadOnlyList<CsvRecord> ReadAll(TextReader reader, CsvOptions? options = null)
        {
            List<CsvRecord> records = new List<CsvRecord>();
            foreach (CsvRecord record in Read(reader, options))
            {
                records.Add(record);
            }
            return records;
        }

        /// <summary>Streams every record from <paramref name="reader"/> asynchronously, honouring <paramref name="cancellationToken"/>.</summary>
        /// <param name="reader">The text to read. Not null.</param>
        /// <param name="cancellationToken">Cancellation token.</param>
        /// <param name="options">The parsing options. Default RFC 4180 options.</param>
        /// <returns>The records, including the header record as the first record.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="reader"/> is null.</exception>
        /// <exception cref="CsvException">A quoted field is never closed, text follows a closing quote, or a row's cell count
        /// does not match <see cref="CsvOptions.ExpectedCellCount"/> when it is set.</exception>
        public static IAsyncEnumerable<CsvRecord> ReadAsync(TextReader reader, CancellationToken cancellationToken = default, CsvOptions? options = null)
        {
            ArgumentNullException.ThrowIfNull(reader);
            return ReadAsyncIterator(reader, cancellationToken, ResolveOptions(options));
        }

        private static CsvOptions ResolveOptions(CsvOptions? options)
        {
            CsvOptions? resolved = options;
            if (resolved == null)
            {
                resolved = new CsvOptions();
            }
            return resolved;
        }

        private static IEnumerable<CsvRecord> ReadIterator(TextReader reader, CsvOptions options)
        {
            CsvScan scan = new CsvScan(options);

            while (true)
            {
                int read = reader.Read();
                if (read < 0)
                {
                    break;
                }
                CsvRecord? record = scan.Accept((char)read);
                if (record != null)
                {
                    yield return record;
                }
            }

            CsvRecord? final = scan.Finish();
            if (final != null)
            {
                yield return final;
            }
        }

        private static async IAsyncEnumerable<CsvRecord> ReadAsyncIterator(TextReader reader, [EnumeratorCancellation] CancellationToken cancellationToken, CsvOptions options)
        {
            CsvScan scan = new CsvScan(options);
            char[] buffer = new char[4096];

            while (true)
            {
                cancellationToken.ThrowIfCancellationRequested();
                int read = await reader.ReadAsync(buffer, 0, buffer.Length).ConfigureAwait(false);
                if (read <= 0)
                {
                    break;
                }
                for (int index = 0; index < read; index++)
                {
                    CsvRecord? record = scan.Accept(buffer[index]);
                    if (record != null)
                    {
                        yield return record;
                    }
                }
            }

            CsvRecord? final = scan.Finish();
            if (final != null)
            {
                yield return final;
            }
        }

        /// <summary>One-pass RFC 4180 state machine shared by the synchronous and asynchronous readers.</summary>
        private sealed class CsvScan
        {
            private const int FieldStart = 0;
            private const int Quoted = 2;
            private const int QuoteInQuoted = 3;
            private const int Unquoted = 1;

            private readonly List<string> _cells = new List<string>();
            private readonly StringBuilder _field = new StringBuilder();
            private readonly CsvOptions _options;

            private int _currentLogicalRow = 1;
            private bool _first = true;
            private bool _lastWasCr;
            private int _line = 1;
            private int _recordStartLine = 1;
            private int _state = FieldStart;

            internal CsvScan(CsvOptions options)
            {
                _options = options;
            }

            /// <summary>Processes one character. Returns the completed record, or null when no record is complete yet.</summary>
            internal CsvRecord? Accept(char current)
            {
                if (IsFirstCharacter(current))
                {
                    return null;
                }

                if (IsCarriageReturnContinuation(current))
                {
                    return null;
                }

                return _state switch
                {
                    Quoted => AcceptQuoted(current),
                    QuoteInQuoted => AcceptQuoteInQuoted(current),
                    _ => AcceptUnquoted(current)
                };
            }

            private bool IsFirstCharacter(char current)
            {
                if (_first)
                {
                    _first = false;
                    return _options.DetectBom && current == '\uFEFF';
                }
                return false;
            }

            private bool IsCarriageReturnContinuation(char current)
            {
                if (_lastWasCr)
                {
                    _lastWasCr = false;
                    return current == '\n';
                }
                return false;
            }

            /// <summary>Handles characters inside a quoted field.</summary>
            private CsvRecord? AcceptQuoted(char current)
            {
                if (current == '"')
                {
                    _state = QuoteInQuoted;
                    return null;
                }
                if (current == '\n')
                {
                    _line++;
                }
                _field.Append(current);
                return null;
            }

            /// <summary>Handles the character immediately after a closing quote inside a quoted field.</summary>
            private CsvRecord? AcceptQuoteInQuoted(char current)
            {
                if (current == '"')
                {
                    _field.Append(current);
                    _state = Quoted;
                    return null;
                }

                if (current == _options.Delimiter)
                {
                    _cells.Add(GetFieldValue());
                    _field.Clear();
                    _state = FieldStart;
                    return null;
                }

                if (current == '\r' || current == '\n')
                {
                    if (current == '\r')
                    {
                        _lastWasCr = true;
                    }
                    return EndRecord();
                }

                throw new CsvException(_currentLogicalRow, _recordStartLine, "Text follows a closing quote.");
            }

            /// <summary>Handles an unquoted character or a structural character.</summary>
            private CsvRecord? AcceptUnquoted(char current)
            {
                if (current == _options.Delimiter)
                {
                    _cells.Add(GetFieldValue());
                    _field.Clear();
                    _state = FieldStart;
                    return null;
                }

                if (current == '\r' || current == '\n')
                {
                    if (current == '\r')
                    {
                        _lastWasCr = true;
                    }
                    return EndRecord();
                }

                if (current == '"')
                {
                    if (_state == FieldStart)
                    {
                        _state = Quoted;
                        return null;
                    }
                    _field.Append(current);
                    _state = Unquoted;
                    return null;
                }

                _field.Append(current);
                _state = Unquoted;
                return null;
            }

            /// <summary>Finishes the stream. Returns the final record when one is pending, or null.</summary>
            internal CsvRecord? Finish()
            {
                if (_state == Quoted)
                {
                    throw new CsvException(_currentLogicalRow, _recordStartLine, "A quoted field is not closed.");
                }
                if (_state == FieldStart && _cells.Count == 0 && _field.Length == 0)
                {
                    return null;
                }

                _cells.Add(GetFieldValue());
                _field.Clear();
                ValidateRowWidth();
                CsvRecord record = new CsvRecord(_currentLogicalRow, _recordStartLine, _cells);
                _cells.Clear();
                _state = FieldStart;
                return record;
            }

            private CsvRecord EndRecord()
            {
                _cells.Add(GetFieldValue());
                _field.Clear();
                ValidateRowWidth();
                CsvRecord record = new CsvRecord(_currentLogicalRow, _recordStartLine, _cells);
                _cells.Clear();
                _state = FieldStart;
                _line++;
                _recordStartLine = _line;
                _currentLogicalRow++;
                return record;
            }

            private string GetFieldValue()
            {
                string value = _field.ToString();
                if (_options.TrimValues)
                {
                    return value.Trim();
                }
                return value;
            }

            private void ValidateRowWidth()
            {
                if (!_options.StrictRowWidth)
                {
                    return;
                }
                if (_options.ExpectedCellCount.HasValue && _cells.Count != _options.ExpectedCellCount.Value)
                {
                    throw new CsvException(_currentLogicalRow, _recordStartLine, "Row has " + _cells.Count + " cells but the header declares " + _options.ExpectedCellCount.Value + ".");
                }
            }
        }
    }
}
