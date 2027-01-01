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
            Dictionary<ExportRecordKind, RowRecordValues> valuesByKind = new Dictionary<ExportRecordKind, RowRecordValues>();
            List<ExportRecordKind> kindOrder = new List<ExportRecordKind>();
            for (int index = 0; index < _map.Columns.Count; index++)
            {
                ExportColumn column = _map.Columns[index];
                if (column.Sensitive || column.RecordKind == null)
                {
                    continue;
                }

                string? cell = GetCell(row, columnIndexes[column.Name]);
                if (cell == null || cell.Length == 0)
                {
                    if (column.Required)
                    {
                        throw new ExportColumnException("Column '" + column.Name + "' is empty on row " + row.LogicalRow + ".");
                    }

                    continue;
                }

                if (!valuesByKind.ContainsKey(column.RecordKind.Value))
                {
                    RowRecordValues values = new RowRecordValues();
                    valuesByKind.Add(column.RecordKind.Value, values);
                    kindOrder.Add(column.RecordKind.Value);
                }

                ApplyColumn(column, cell, valuesByKind[column.RecordKind.Value]);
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

        private static string? GetCell(CsvRecord row, int index)
        {
            if (index < row.Cells.Count)
            {
                return row.Cells[index];
            }

            return null;
        }

        private static void ApplyColumn(ExportColumn column, string cell, RowRecordValues values)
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
                    values.Amount = ParseAmount(column, cell);
                    break;
                case "Date":
                    values.Date = ExportDateTime.Parse(column, cell);
                    break;
            }
        }

        private static decimal ParseAmount(ExportColumn column, string text)
        {
            if (!decimal.TryParse(text, NumberStyles.Number, CultureInfo.InvariantCulture, out decimal value))
            {
                throw new ExportColumnException("Column '" + column.Name + "' has a value that is not a decimal: '" + text + "'.");
            }

            return value;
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
