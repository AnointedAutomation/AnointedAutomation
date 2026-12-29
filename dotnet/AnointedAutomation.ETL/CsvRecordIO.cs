// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Runtime.CompilerServices;
using System.Threading;
using System.Threading.Tasks;

namespace AnointedAutomation.ETL
{
    /// <summary>CSV record reader producing MigrationRecords using the shared CSV utilities. Preserves exact field text.</summary>
    public sealed class CsvRecordSource : IRecordSource
    {
        private readonly bool _leaveOpen;
        private readonly string _keyField;
        private readonly CsvOptions _options;
        private readonly TextReader _reader;
        private bool _consumed;

        /// <summary>Creates source.</summary>
        public CsvRecordSource(TextReader reader, CsvOptions options, string keyField, bool leaveOpen = false)
        {
            _reader = reader ?? throw new ArgumentNullException(nameof(reader));
            _options = options ?? throw new ArgumentNullException(nameof(options));
            if (string.IsNullOrWhiteSpace(keyField)) { throw new ArgumentException("keyField is required.", nameof(keyField)); }
            _keyField = keyField;
            _leaveOpen = leaveOpen;
        }

        /// <summary>Capabilities.</summary>
        public AdapterCapabilities Capabilities { get; } = new AdapterCapabilities(true, false, true, true, false, false);

        /// <summary>Disposes reader unless left open.</summary>
        public ValueTask DisposeAsync()
        {
            if (!_leaveOpen) { _reader.Dispose(); }
            return ValueTask.CompletedTask;
        }

        /// <summary>Reads records.</summary>
        public async IAsyncEnumerable<MigrationRecord> ReadAsync([EnumeratorCancellation] CancellationToken cancellationToken)
        {
            if (_consumed) { throw new InvalidOperationException("CSV source can only be read once."); }
            _consumed = true;
            IReadOnlyList<string>? header = null;
            await foreach (CsvRecord row in CsvRecordReader.ReadAsync(_reader, cancellationToken, _options).ConfigureAwait(false))
            {
                cancellationToken.ThrowIfCancellationRequested();
                if (header == null)
                {
                    if (_options.IncludeHeader)
                    {
                        header = ValidateHeader(row.Cells, _keyField);
                        continue;
                    }
                    header = BuildGeneratedHeader(row.Cells.Count);
                }

                yield return ReadDataRow(header, row);
            }
        }

        private static IReadOnlyList<string> BuildGeneratedHeader(int count)
        {
            List<string> header = new List<string>(count);
            for (int i = 0; i < count; i++) { header.Add("column" + (i + 1).ToString(CultureInfo.InvariantCulture)); }
            return header;
        }

        private FieldValue DecodeCell(string raw)
        {
            if (_options.NullSentinel != null && string.Equals(raw, _options.NullSentinel, StringComparison.Ordinal))
            {
                return FieldValue.Null();
            }
            if (_options.EmptyStringIsNull && raw.Length == 0)
            {
                return FieldValue.Null();
            }
            return FieldValue.FromString(raw);
        }

        private static string KeyToString(FieldValue value, int line)
        {
            if (value.Kind == FieldValueKind.Null || value.Kind == FieldValueKind.Absent)
            {
                throw new FormatException("CSV key is null/absent at line " + line.ToString(CultureInfo.InvariantCulture) + ".");
            }
            if (value.Kind != FieldValueKind.String)
            {
                throw new FormatException("CSV key must be string at line " + line.ToString(CultureInfo.InvariantCulture) + ".");
            }
            string text = (string)value.Value!;
            if (string.IsNullOrEmpty(text)) { throw new FormatException("CSV key is empty at line " + line.ToString(CultureInfo.InvariantCulture) + "."); }
            return text;
        }

        private MigrationRecord ReadDataRow(IReadOnlyList<string> header, CsvRecord row)
        {
            if (row.Cells.Count > header.Count)
            {
                throw new FormatException("CSV row has more cells than header at line " + row.PhysicalLine.ToString(CultureInfo.InvariantCulture) + ".");
            }
            Dictionary<string, FieldValue> fields = new Dictionary<string, FieldValue>(StringComparer.Ordinal);
            for (int i = 0; i < header.Count; i++)
            {
                string name = header[i];
                if (i >= row.Cells.Count)
                {
                    fields[name] = _options.DistinguishAbsentAsMissingColumn ? FieldValue.Absent() : FieldValue.Null();
                }
                else
                {
                    fields[name] = DecodeCell(row.Cells[i]);
                }
            }
            if (!fields.TryGetValue(_keyField, out FieldValue? keyValue))
            {
                throw new FormatException("CSV missing key field '" + _keyField + "' at line " + row.PhysicalLine.ToString(CultureInfo.InvariantCulture) + ".");
            }
            string key = KeyToString(keyValue, row.PhysicalLine);
            return new MigrationRecord(key, fields, row.PhysicalLine);
        }

        private static IReadOnlyList<string> ValidateHeader(IReadOnlyList<string> cells, string keyField)
        {
            HashSet<string> seen = new HashSet<string>(StringComparer.Ordinal);
            List<string> header = new List<string>(cells.Count);
            for (int i = 0; i < cells.Count; i++)
            {
                string name = cells[i];
                if (string.IsNullOrEmpty(name)) { throw new FormatException("CSV header cell is empty at column " + (i + 1).ToString(CultureInfo.InvariantCulture) + "."); }
                if (!seen.Add(name)) { throw new FormatException("CSV header contains duplicate column '" + name + "'."); }
                header.Add(name);
            }
            if (!seen.Contains(keyField)) { throw new FormatException("CSV header missing key field '" + keyField + "'."); }
            return header;
        }
    }

    /// <summary>Writes MigrationRecords as CSV atomically to a target path using the shared CSV writer.</summary>
    public sealed class CsvRecordTarget : IRecordTarget
    {
        private readonly IReadOnlyList<string> _columns;
        private readonly AtomicTextFile _file;
        private readonly string _keyField;
        private readonly CsvOptions _options;
        private bool _headerWritten;

        /// <summary>Creates target.</summary>
        public CsvRecordTarget(string path, CsvOptions options, IReadOnlyList<string> columns, string keyField)
        {
            if (string.IsNullOrWhiteSpace(path)) { throw new ArgumentException("path is required.", nameof(path)); }
            _options = options ?? throw new ArgumentNullException(nameof(options));
            _file = new AtomicTextFile(Path.GetFullPath(path), _options.Encoding);
            _columns = columns ?? throw new ArgumentNullException(nameof(columns));
            if (_columns.Count == 0) { throw new ArgumentException("columns must not be empty.", nameof(columns)); }
            if (string.IsNullOrWhiteSpace(keyField)) { throw new ArgumentException("keyField is required.", nameof(keyField)); }
            HashSet<string> seen = new HashSet<string>(StringComparer.Ordinal);
            foreach (string col in _columns)
            {
                if (string.IsNullOrEmpty(col)) { throw new ArgumentException("Column name must not be empty.", nameof(columns)); }
                if (!seen.Add(col)) { throw new ArgumentException("Duplicate column '" + col + "'.", nameof(columns)); }
            }
            if (!seen.Contains(keyField)) { throw new ArgumentException("Columns must include key field.", nameof(keyField)); }
            _keyField = keyField;
        }

        /// <summary>Capabilities.</summary>
        public AdapterCapabilities Capabilities { get; } = new AdapterCapabilities(false, true, true, true, false, false);

        /// <summary>Aborts and deletes temp file.</summary>
        public Task AbortAsync(CancellationToken cancellationToken)
        {
            return _file.AbortAsync(cancellationToken);
        }

        /// <summary>Commits temp file atomically.</summary>
        public async Task CompleteAsync(CancellationToken cancellationToken)
        {
            await _file.CompleteAsync(cancellationToken).ConfigureAwait(false);
        }

        /// <summary>Disposes writer.</summary>
        public async ValueTask DisposeAsync()
        {
            await _file.DisposeAsync().ConfigureAwait(false);
        }

        /// <summary>Prepares temp file.</summary>
        public async Task PrepareAsync(CancellationToken cancellationToken)
        {
            await _file.PrepareAsync(cancellationToken).ConfigureAwait(false);
        }

        /// <summary>Writes batch.</summary>
        public async Task<IReadOnlyList<RecordOutcome>> WriteBatchAsync(IReadOnlyList<MigrationRecord> batch, bool dryRun, CancellationToken cancellationToken)
        {
            ArgumentNullException.ThrowIfNull(batch);
            List<RecordOutcome> outcomes = new List<RecordOutcome>(batch.Count);
            if (!dryRun && !_headerWritten && _options.IncludeHeader)
            {
                CsvRecordWriter.Write(_file.Writer, new[] { new CsvRecord(1, 1, _columns) }, _options);
                _headerWritten = true;
            }
            foreach (MigrationRecord record in batch)
            {
                cancellationToken.ThrowIfCancellationRequested();
                outcomes.Add(WriteOne(record, dryRun));
            }
            if (!dryRun) { await _file.FlushAsync(cancellationToken).ConfigureAwait(false); }
            return outcomes;
        }

        private List<string> BuildCells(MigrationRecord record)
        {
            List<string> cells = new List<string>(_columns.Count);
            foreach (string col in _columns)
            {
                record.Fields.TryGetValue(col, out FieldValue? value);
                cells.Add(EncodeCell(value == null ? FieldValue.Absent() : value));
            }
            return cells;
        }

        private string EncodeCell(FieldValue value)
        {
            switch (value.Kind)
            {
                case FieldValueKind.Absent:
                case FieldValueKind.Null:
                    return NullToken();
                case FieldValueKind.String:
                    return (string)value.Value!;
                case FieldValueKind.Boolean:
                    return ((bool)value.Value!) ? "true" : "false";
                case FieldValueKind.Int64:
                    return ((long)value.Value!).ToString(CultureInfo.InvariantCulture);
                case FieldValueKind.Decimal:
                    return ((decimal)value.Value!).ToString(CultureInfo.InvariantCulture);
                case FieldValueKind.DateTimeOffset:
                    return ((DateTimeOffset)value.Value!).ToString("o", CultureInfo.InvariantCulture);
                default:
                    throw new InvalidOperationException("Unsupported CSV value kind: " + value.Kind + ".");
            }
        }

        private string? GetRecordError(MigrationRecord record)
        {
            foreach (KeyValuePair<string, FieldValue> pair in record.Fields)
            {
                if (!HasColumn(pair.Key))
                {
                    return "Unknown target column '" + pair.Key + "'.";
                }
                if (pair.Value.Kind == FieldValueKind.Json || pair.Value.Kind == FieldValueKind.Binary || pair.Value.Kind == FieldValueKind.Double || pair.Value.Kind == FieldValueKind.ObjectId)
                {
                    return "Unsupported CSV target type for field '" + pair.Key + "': " + pair.Value.Kind + ".";
                }
            }
            return null;
        }

        private bool HasColumn(string name)
        {
            for (int i = 0; i < _columns.Count; i++)
            {
                if (string.Equals(_columns[i], name, StringComparison.Ordinal)) { return true; }
            }
            return false;
        }

        private string NullToken()
        {
            string? sentinel = _options.NullSentinel;
            if (sentinel == null) { return string.Empty; }
            return sentinel;
        }

        private RecordOutcome WriteOne(MigrationRecord record, bool dryRun)
        {
            RecordOutcome? missingKey = RecordSupport.MissingKey(record, _keyField);
            if (missingKey != null)
            {
                return missingKey;
            }
            string? error = GetRecordError(record);
            if (error != null)
            {
                return new RecordOutcome(record.SourceKey, RecordOutcomeKind.Quarantined, null, error);
            }
            if (dryRun)
            {
                return RecordSupport.WouldWrite(record);
            }
            CsvRecordWriter.Write(_file.Writer, new[] { new CsvRecord(1, 1, BuildCells(record)) }, _options);
            return new RecordOutcome(record.SourceKey, RecordOutcomeKind.Written, record.SourceKey, null);
        }
    }
}
