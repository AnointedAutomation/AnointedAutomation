// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Threading;
using System.Threading.Tasks;

namespace AnointedAutomation.ETL
{
    /// <summary>The result of reading an export file: the neutral records and the dropped sensitive columns.</summary>
    public sealed class ExportSourceReadResult
    {
        /// <summary>Creates the result.</summary>
        /// <param name="records">The parsed neutral records, in file order.</param>
        /// <param name="droppedColumns">The sensitive columns that were present in the file and dropped at parse time.</param>
        public ExportSourceReadResult(IReadOnlyList<ExportRecord> records, IReadOnlyList<string> droppedColumns)
        {
            Records = records;
            DroppedColumns = droppedColumns;
        }

        /// <summary>Gets the parsed neutral records, in file order.</summary>
        public IReadOnlyList<ExportRecord> Records { get; }

        /// <summary>Gets the sensitive columns that were present in the file and dropped at parse time.</summary>
        public IReadOnlyList<string> DroppedColumns { get; }
    }

    /// <summary>
    /// A file-based, read-only export source reader: it validates the file header against a versioned column map,
    /// drops sensitive columns at parse time, and maps the remaining columns to shared neutral records.
    /// </summary>
    public sealed class ExportCsvReader
    {
        private readonly ExportColumnMap _map;
        private readonly HashSet<string> _mapColumnNames;
        private readonly Dictionary<ExportColumn, TimeZoneInfo> _timeZones;

        /// <summary>Creates a reader for one column map.</summary>
        /// <param name="map">The column map. Not null.</param>
        public ExportCsvReader(ExportColumnMap map)
        {
            if (map == null)
            {
                throw new ArgumentNullException(nameof(map));
            }

            _map = map;
            Map = map;
            _timeZones = new Dictionary<ExportColumn, TimeZoneInfo>();
            for (int index = 0; index < map.Columns.Count; index++)
            {
                ExportColumn column = map.Columns[index];
                if (!string.IsNullOrWhiteSpace(column.TimeZone) && string.Equals(column.Property, "Date", StringComparison.Ordinal))
                {
                    _timeZones.Add(column, ExportDateTime.ResolveTimeZone(column.TimeZone));
                }
            }

            HashSet<string> names = new HashSet<string>(StringComparer.Ordinal);
            for (int index = 0; index < map.Columns.Count; index++)
            {
                names.Add(map.Columns[index].Name);
            }

            _mapColumnNames = names;
        }

        /// <summary>Gets the column map the reader validates files against.</summary>
        public ExportColumnMap Map { get; }

        /// <summary>Reads every record from <paramref name="reader"/> and maps them to neutral records.</summary>
        /// <param name="reader">The text to read. Not null.</param>
        /// <param name="options">The CSV parsing options. Default RFC 4180 options.</param>
        /// <returns>The parsed neutral records and the dropped sensitive columns.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="reader"/> is null.</exception>
        /// <exception cref="ExportColumnException">The file has no header, its header does not match the column map, or a value is invalid.</exception>
        /// <exception cref="CsvException">The CSV stream cannot be parsed.</exception>
        public ExportSourceReadResult Read(TextReader reader, CsvOptions? options = null)
        {
            ArgumentNullException.ThrowIfNull(reader);
            CsvOptions resolved = ResolveOptions(options);
            IReadOnlyList<CsvRecord> records = CsvRecordReader.ReadAll(reader, resolved);
            return ReadRecords(records);
        }

        /// <summary>Streams every record from <paramref name="reader"/> asynchronously and maps them to neutral records.</summary>
        /// <param name="reader">The text to read. Not null.</param>
        /// <param name="cancellationToken">Cancellation token.</param>
        /// <param name="options">The CSV parsing options. Default RFC 4180 options.</param>
        /// <returns>The parsed neutral records and the dropped sensitive columns.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="reader"/> is null.</exception>
        /// <exception cref="ExportColumnException">The file has no header, its header does not match the column map, or a value is invalid.</exception>
        /// <exception cref="CsvException">The CSV stream cannot be parsed.</exception>
        public async Task<ExportSourceReadResult> ReadAsync(TextReader reader, CancellationToken cancellationToken = default, CsvOptions? options = null)
        {
            ArgumentNullException.ThrowIfNull(reader);
            CsvOptions resolved = ResolveOptions(options);
            List<CsvRecord> records = new List<CsvRecord>();
            await foreach (CsvRecord record in CsvRecordReader.ReadAsync(reader, cancellationToken, resolved))
            {
                records.Add(record);
            }

            return ReadRecords(records);
        }

        /// <summary>Maps CSV records, whose first record is the header, to neutral records.</summary>
        /// <param name="records">The CSV records, including the header as the first record.</param>
        /// <returns>The parsed neutral records and the dropped sensitive columns.</returns>
        /// <exception cref="ExportColumnException">The header does not match the column map.</exception>
        public ExportSourceReadResult ReadRecords(IReadOnlyList<CsvRecord> records)
        {
            if (records == null)
            {
                throw new ArgumentNullException(nameof(records));
            }

            if (records.Count == 0)
            {
                throw new ExportColumnException("The file has no header record.");
            }

            CsvRecord header = records[0];
            ValidateHeader(header);
            Dictionary<string, int> columnIndexes = BuildColumnIndexes(header);
            List<string> droppedColumns = CollectDroppedColumns(columnIndexes);

            List<ExportRecord> parsedRecords = new List<ExportRecord>();
            for (int rowIndex = 1; rowIndex < records.Count; rowIndex++)
            {
                List<ExportRecord> rowRecords = ReadRow(records[rowIndex], columnIndexes);
                for (int index = 0; index < rowRecords.Count; index++)
                {
                    parsedRecords.Add(rowRecords[index]);
                }
            }

            return new ExportSourceReadResult(parsedRecords, droppedColumns);
        }

        /// <summary>Streams every record from <paramref name="reader"/> asynchronously without buffering the file.</summary>
        /// <param name="reader">The text to read. Not null.</param>
        /// <param name="cancellationToken">Cancellation token.</param>
        /// <param name="options">The CSV parsing options. Default RFC 4180 options.</param>
        /// <returns>The parsed neutral records in file order.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="reader"/> is null.</exception>
        /// <exception cref="ExportColumnException">The file has no header, its header does not match the column map, or a value is invalid.</exception>
        /// <exception cref="CsvException">The CSV stream cannot be parsed.</exception>
        public IAsyncEnumerable<ExportRecord> ReadAsyncRecords(TextReader reader, CancellationToken cancellationToken = default, CsvOptions? options = null)
        {
            ArgumentNullException.ThrowIfNull(reader);
            return ReadAsyncRecordsCore(reader, cancellationToken, options);
        }

        private async IAsyncEnumerable<ExportRecord> ReadAsyncRecordsCore(TextReader reader, [System.Runtime.CompilerServices.EnumeratorCancellation] CancellationToken cancellationToken, CsvOptions? options)
        {
            CsvOptions resolved = ResolveOptions(options);
            IAsyncEnumerator<CsvRecord> enumerator = CsvRecordReader.ReadAsync(reader, cancellationToken, resolved).GetAsyncEnumerator(cancellationToken);
            try
            {
                if (!await enumerator.MoveNextAsync().ConfigureAwait(false))
                {
                    throw new ExportColumnException("The file has no header record.");
                }

                CsvRecord header = enumerator.Current;
                ValidateHeader(header);
                Dictionary<string, int> columnIndexes = BuildColumnIndexes(header);
                while (await enumerator.MoveNextAsync().ConfigureAwait(false))
                {
                    List<ExportRecord> rowRecords = ReadRow(enumerator.Current, columnIndexes);
                    for (int index = 0; index < rowRecords.Count; index++)
                    {
                        yield return rowRecords[index];
                    }
                }
            }
            finally
            {
                await enumerator.DisposeAsync().ConfigureAwait(false);
            }
        }

        private static CsvOptions ResolveOptions(CsvOptions? options)
        {
            if (options != null)
            {
                return options;
            }

            return new CsvOptions();
        }

        private void ValidateHeader(CsvRecord header)
        {
            HashSet<string> declared = new HashSet<string>(StringComparer.Ordinal);
            for (int index = 0; index < header.Cells.Count; index++)
            {
                if (!declared.Add(header.Cells[index]))
                {
                    throw new ExportColumnException("Duplicate column '" + header.Cells[index] + "' in the header.");
                }
            }

            for (int index = 0; index < header.Cells.Count; index++)
            {
                if (!_mapColumnNames.Contains(header.Cells[index]))
                {
                    throw new ExportColumnException("Unknown column '" + header.Cells[index] + "' in the header.");
                }
            }

            for (int index = 0; index < _map.Columns.Count; index++)
            {
                ExportColumn column = _map.Columns[index];
                if (!declared.Contains(column.Name))
                {
                    throw new ExportColumnException("Column '" + column.Name + "' is missing from the header.");
                }
            }
        }

        private static Dictionary<string, int> BuildColumnIndexes(CsvRecord header)
        {
            Dictionary<string, int> columnIndexes = new Dictionary<string, int>();
            for (int index = 0; index < header.Cells.Count; index++)
            {
                columnIndexes[header.Cells[index]] = index;
            }

            return columnIndexes;
        }

        private List<string> CollectDroppedColumns(Dictionary<string, int> columnIndexes)
        {
            List<string> droppedColumns = new List<string>();
            for (int index = 0; index < _map.Columns.Count; index++)
            {
                ExportColumn column = _map.Columns[index];
                if (column.Sensitive && columnIndexes.ContainsKey(column.Name))
                {
                    droppedColumns.Add(column.Name);
                }
            }

            return droppedColumns;
        }

        private List<ExportRecord> ReadRow(CsvRecord row, Dictionary<string, int> columnIndexes)
        {
            RowAccumulator accumulator = new RowAccumulator();
            for (int index = 0; index < _map.Columns.Count; index++)
            {
                ExportColumn column = _map.Columns[index];
                accumulator.Add(column, GetCell(row, columnIndexes[column.Name]), row.LogicalRow, _timeZones);
            }

            return accumulator.CreateRecords(row.LogicalRow);
        }

        /// <summary>Accumulates the records one CSV row contributes, sharing row-level values across record kinds.</summary>
        private sealed class RowAccumulator
        {
            private const string ColumnPrefix = "Column '";
            private readonly Dictionary<ExportRecordKind, string> emptyAmounts = new Dictionary<ExportRecordKind, string>();
            private readonly List<ExportRecordKind> kindOrder = new List<ExportRecordKind>();
            private readonly HashSet<ExportRecordKind> kindsWithAmount = new HashSet<ExportRecordKind>();
            private readonly HashSet<ExportRecordKind> kindsWithCurrency = new HashSet<ExportRecordKind>();
            private readonly HashSet<ExportRecordKind> kindsWithDate = new HashSet<ExportRecordKind>();
            private readonly HashSet<ExportRecordKind> kindsWithProvider = new HashSet<ExportRecordKind>();
            private readonly RowRecordValues shared = new RowRecordValues();
            private readonly Dictionary<ExportRecordKind, RowRecordValues> valuesByKind = new Dictionary<ExportRecordKind, RowRecordValues>();

            public void Add(ExportColumn column, string? cell, int row, Dictionary<ExportColumn, TimeZoneInfo> timeZones)
            {
                if (column.Sensitive || column.RecordKind == null)
                {
                    return;
                }

                if (cell == null || cell.Length == 0)
                {
                    HandleEmpty(column, row);
                    return;
                }

                RowRecordValues values = GetOrCreate(column.RecordKind.Value);
                ApplyColumn(column, cell, values, row, timeZones);
                TrackShared(column, cell, values);
                TrackAmount(column, column.RecordKind.Value);
            }

            private void HandleEmpty(ExportColumn column, int row)
            {
                if (column.Required)
                {
                    throw new ExportColumnException(ColumnPrefix + column.Name + "' is empty on row " + row + ".");
                }

                if (string.Equals(column.Property, "Amount", StringComparison.Ordinal))
                {
                    emptyAmounts[column.RecordKind!.Value] = column.Name;
                }
            }

            private RowRecordValues GetOrCreate(ExportRecordKind kind)
            {
                if (!valuesByKind.ContainsKey(kind))
                {
                    RowRecordValues values = new RowRecordValues();
                    valuesByKind.Add(kind, values);
                    kindOrder.Add(kind);
                }

                return valuesByKind[kind];
            }

            private void TrackShared(ExportColumn column, string cell, RowRecordValues values)
            {
                if (string.Equals(column.Property, "ProviderId", StringComparison.Ordinal))
                {
                    shared.ProviderId = cell;
                    kindsWithProvider.Add(column.RecordKind!.Value);
                }
                else if (string.Equals(column.Property, "Currency", StringComparison.Ordinal))
                {
                    shared.Currency = cell;
                    kindsWithCurrency.Add(column.RecordKind!.Value);
                }
                else if (string.Equals(column.Property, "Date", StringComparison.Ordinal))
                {
                    shared.Date = values.Date;
                    kindsWithDate.Add(column.RecordKind!.Value);
                }
            }

            private void TrackAmount(ExportColumn column, ExportRecordKind kind)
            {
                if (string.Equals(column.Property, "Amount", StringComparison.Ordinal))
                {
                    kindsWithAmount.Add(kind);
                }
            }

            public List<ExportRecord> CreateRecords(int row)
            {
                for (int index = 0; index < kindOrder.Count; index++)
                {
                    ExportRecordKind kind = kindOrder[index];
                    RowRecordValues values = valuesByKind[kind];
                    if (!kindsWithProvider.Contains(kind))
                    {
                        values.ProviderId = shared.ProviderId;
                    }

                    if (!kindsWithCurrency.Contains(kind))
                    {
                        values.Currency = shared.Currency;
                    }

                    if (!kindsWithDate.Contains(kind))
                    {
                        values.Date = shared.Date;
                    }

                    if (values.RecordId != null && !kindsWithAmount.Contains(kind) && emptyAmounts.TryGetValue(kind, out string? emptyAmountColumn))
                    {
                        throw new ExportColumnException(ColumnPrefix + emptyAmountColumn + "' is empty on row " + row + ".");
                    }
                }

                List<ExportRecord> rowRecords = new List<ExportRecord>();
                for (int index = 0; index < kindOrder.Count; index++)
                {
                    rowRecords.Add(CreateRecord(kindOrder[index], valuesByKind[kindOrder[index]]));
                }

                return rowRecords;
            }

            private static ExportRecord CreateRecord(ExportRecordKind kind, RowRecordValues values)
            {
                return new ExportRecord(kind, values.ProviderId, values.RecordId, values.Currency, values.Amount, values.Date);
            }

            private static void ApplyColumn(ExportColumn column, string cell, RowRecordValues values, int row, Dictionary<ExportColumn, TimeZoneInfo> timeZones)
            {
                switch (column.Property)
                {
                    case "ProviderId":
                        values.ProviderId = cell;
                        break;
                    case "RecordId":
                        values.RecordId = cell;
                        break;
                    case "Currency":
                        values.Currency = cell;
                        break;
                    case "Amount":
                        values.Amount = ParseAmount(column, cell, row);
                        break;
                    case "Date":
                        values.Date = ExportDateTime.Parse(column, cell, row, timeZones[column]);
                        break;
                }
            }

            private static decimal ParseAmount(ExportColumn column, string text, int row)
            {
                if (!decimal.TryParse(text, NumberStyles.Number, CultureInfo.InvariantCulture, out decimal value))
                {
                    throw new ExportColumnException(ColumnPrefix + column.Name + "' has a value that is not a decimal on row " + row + ".");
                }

                return value;
            }
        }

        private static string? GetCell(CsvRecord row, int index)
        {
            if (index < row.Cells.Count)
            {
                return row.Cells[index];
            }

            return null;
        }

        /// <summary>The values one row contributes to each record kind it produces.</summary>
        private sealed class RowRecordValues
        {
            public string? ProviderId { get; set; }
            public string? RecordId { get; set; }
            public string? Currency { get; set; }
            public decimal Amount { get; set; }
            public DateTimeOffset? Date { get; set; }
        }
    }
}
