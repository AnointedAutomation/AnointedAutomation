// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.Json.Nodes;
using System.Threading;
using System.Threading.Tasks;
using AnointedAutomation.ETL;
using AnointedAutomation.Logging;
using ClosedXML.Excel;

namespace AnointedAutomation.Adapter.Excel
{
    /// <summary>An Excel workbook target adapter. Writes rows to a named worksheet by target key, creating the
    /// workbook and sheet when they do not exist. Writes are formula-injection-safe and leading zeros are
    /// preserved. No automatic DDL beyond ensuring the worksheet exists; transactions are not supported.</summary>
    public sealed class ExcelTargetAdapter : ITargetAdapter
    {
        private readonly bool overwriteExisting;
        private readonly string filePath;
        private readonly string keyColumnName;
        private readonly string sheetName;

        /// <summary>Creates a target adapter for a worksheet.</summary>
        /// <param name="filePath">Path to an .xlsx workbook. Created when first written if missing.</param>
        /// <param name="sheetName">Worksheet name. Created when first written if missing.</param>
        /// <param name="keyColumnName">Key column used for readback, insert-conflict detection and upsert.</param>
        /// <param name="allowedRoot">Optional directory that must contain the workbook; paths outside it are rejected.</param>
        /// <param name="overwriteExisting">When false (the default), an existing output file is not overwritten.</param>
        public ExcelTargetAdapter(string filePath, string sheetName, string keyColumnName, string? allowedRoot = null, bool overwriteExisting = false)
        {
            if (string.IsNullOrWhiteSpace(filePath))
            {
                throw new ArgumentException("The file path must not be empty.", nameof(filePath));
            }

            if (!ExcelTypeMap.IsValidSheetName(sheetName))
            {
                throw new ArgumentException("The worksheet name '" + sheetName + "' is not a valid Excel sheet name.", nameof(sheetName));
            }

            if (string.IsNullOrWhiteSpace(keyColumnName))
            {
                throw new ArgumentException("The key column name must not be empty.", nameof(keyColumnName));
            }

            string extension = Path.GetExtension(filePath);
            if (!string.Equals(extension, ".xlsx", StringComparison.OrdinalIgnoreCase))
            {
                throw new NotSupportedException("Only .xlsx workbooks are supported.");
            }

            if (allowedRoot != null)
            {
                ExcelTypeMap.EnsureWithinRoot(filePath, allowedRoot);
            }

            this.filePath = filePath;
            this.keyColumnName = keyColumnName;
            this.overwriteExisting = overwriteExisting;
            this.sheetName = sheetName;
        }

        /// <summary>Gets capabilities: read, write, upsert, readback; no transactions.</summary>
        public ProviderCapabilities Capabilities
        {
            get
            {
                return new ProviderCapabilities(canRead: true, canWrite: true, canUpsert: true, canReadBack: true, supportsTransactions: false);
            }
        }

        /// <summary>Gets the provider name.</summary>
        public string Name
        {
            get { return "Excel"; }
        }

        /// <summary>Gets the discovered target schema from the worksheet header row.</summary>
        public Task<DataSchema> DiscoverSchemaAsync(CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            return Task.FromResult<DataSchema>(new DataSchema(this.sheetName, LoadSchema()));
        }

        /// <summary>Checks whether a target key exists in the worksheet.</summary>
        public Task<JsonObject?> FindByKeyAsync(string targetKey, CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            return Task.FromResult(FindByKey(targetKey));
        }

        /// <summary>Writes a row by target key using insert or upsert.</summary>
        public Task<WriteReceipt> WriteAsync(string targetKey, JsonObject row, ApplyMode mode, CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (row == null)
            {
                throw new ArgumentNullException(nameof(row));
            }

            WriteReceipt? blocked = CheckWritePreconditions(mode, targetKey);
            if (blocked != null)
            {
                return Task.FromResult(blocked);
            }

            try
            {
                List<string> columns = SelectColumns(row);
                EnsureKeyColumn(row, columns);
                WriteReceipt receipt = mode == ApplyMode.Insert ? InsertRow(columns, row) : UpsertRow(columns, row);
                return Task.FromResult(receipt);
            }
            catch (IOException exception)
            {
                LogMessage.Warning("ExcelTargetAdapter.WriteAsync: write failed.", exception, ("path", this.filePath), ("key", targetKey));
                return Task.FromResult(new WriteReceipt(WriteStatus.Failed, "Write failed for target key '" + targetKey + "': " + exception.Message));
            }
            catch (UnauthorizedAccessException exception)
            {
                LogMessage.Warning("ExcelTargetAdapter.WriteAsync: access denied writing the workbook.", exception, ("path", this.filePath), ("key", targetKey));
                return Task.FromResult(new WriteReceipt(WriteStatus.Failed, "Write failed for target key '" + targetKey + "': " + exception.Message));
            }
        }

        private WriteReceipt? CheckWritePreconditions(ApplyMode mode, string targetKey)
        {
            if (mode != ApplyMode.Insert && mode != ApplyMode.Upsert)
            {
                throw new InvalidOperationException("The apply mode '" + mode + "' is not supported.");
            }

            if (!this.overwriteExisting && File.Exists(this.filePath))
            {
                LogMessage.Warning("ExcelTargetAdapter.WriteAsync: the output file already exists.", ("path", this.filePath), ("key", targetKey));
                return new WriteReceipt(WriteStatus.Failed, "Output file already exists at '" + this.filePath + "'.");
            }

            return null;
        }

        private static List<string> EnsureHeaderRow(IXLWorksheet sheet, List<string> columns)
        {
            List<string> headers = ReadHeaderRow(sheet);
            if (headers.Count > 0)
            {
                return headers;
            }

            for (int i = 0; i < columns.Count; i++)
            {
                sheet.Cell(1, i + 1).Value = columns[i];
                headers.Add(columns[i]);
            }

            return headers;
        }

        private void EnsureKeyColumn(JsonObject row, List<string> columns)
        {
            if (!row.ContainsKey(this.keyColumnName))
            {
                throw new InvalidOperationException("The mapped row does not contain the key column '" + this.keyColumnName + "'.");
            }

            if (!columns.Contains(this.keyColumnName))
            {
                throw new InvalidOperationException("The target worksheet does not contain the key column '" + this.keyColumnName + "'.");
            }
        }

        private JsonObject? FindByKey(string targetKey)
        {
            if (!File.Exists(this.filePath))
            {
                return null;
            }

            using XLWorkbook workbook = new XLWorkbook(this.filePath);
            IXLWorksheet? sheet = workbook.Worksheet(this.sheetName);
            if (sheet == null)
            {
                return null;
            }

            return FindByKey(sheet, this.keyColumnName, targetKey);
        }

        private static JsonObject? FindByKey(IXLWorksheet sheet, string keyColumnName, string targetKey)
        {
            List<string> headers = ReadHeaderRow(sheet);
            int keyIndex = headers.IndexOf(keyColumnName);
            if (keyIndex < 0)
            {
                return null;
            }

            int rowNumber = RowIndexForKey(sheet, keyIndex, targetKey);
            if (rowNumber < 0)
            {
                return null;
            }

            JsonObject row = new JsonObject();
            for (int i = 0; i < headers.Count; i++)
            {
                IXLCell cell = sheet.Cell(rowNumber, i + 1);
                object? cellValue = ExcelTypeMap.ReadCellObject(cell);
                FieldType type = ExcelTypeMap.ToFieldType(cellValue);
                row[headers[i]] = ExcelTypeMap.ToJsonNode(cellValue, type, headers[i]);
            }

            return row;
        }

        private static string FormatNode(JsonNode? value)
        {
            return value == null ? "<null>" : value.ToJsonString();
        }

        private static int GetNextRowNumber(IXLWorksheet sheet)
        {
            int last = 0;
            foreach (IXLRow row in sheet.RowsUsed())
            {
                last = Math.Max(last, row.RowNumber());
            }

            return last + 1;
        }

        private static IXLWorksheet GetOrCreateSheet(XLWorkbook workbook, string sheetName)
        {
            IXLWorksheet? sheet = workbook.Worksheets.Contains(sheetName) ? workbook.Worksheet(sheetName) : null;
            if (sheet == null)
            {
                sheet = workbook.AddWorksheet(sheetName);
            }

            return sheet;
        }

        private static string GetStringValue(JsonNode? value)
        {
            if (value is JsonValue jv && jv.TryGetValue<string>(out string? text))
            {
                return text;
            }

            if (value != null)
            {
                return value.ToJsonString();
            }

            return string.Empty;
        }

        private WriteReceipt InsertRow(List<string> columns, JsonObject row)
        {
            try
            {
                using XLWorkbook workbook = LoadOrCreateWorkbook();
                IXLWorksheet sheet = GetOrCreateSheet(workbook, this.sheetName);
                List<string> headers = EnsureHeaderRow(sheet, columns);
                string missing = MissingColumn(headers, columns);
                if (missing.Length > 0)
                {
                    return new WriteReceipt(WriteStatus.Failed, "The worksheet does not contain the column '" + missing + "'.");
                }

                string keyValue = GetStringValue(row[this.keyColumnName]);
                int keyIndex = headers.IndexOf(this.keyColumnName);
                if (RowIndexForKey(sheet, keyIndex, keyValue) >= 0)
                {
                    return new WriteReceipt(WriteStatus.Failed, "Insert failed for target key '" + keyValue + "': the key already exists.");
                }

                int rowNumber = GetNextRowNumber(sheet);
                WriteRow(sheet, rowNumber, headers, columns, row);
                SaveWorkbook(workbook);
                return new WriteReceipt(WriteStatus.Applied, "Row inserted.");
            }
            catch (IOException exception)
            {
                LogMessage.Warning("ExcelTargetAdapter.InsertRow: insert failed.", exception, ("path", this.filePath), ("key", TargetKeyValue(row)));
                return new WriteReceipt(WriteStatus.Failed, "Insert failed for target key '" + TargetKeyValue(row) + "': " + exception.Message);
            }
            catch (UnauthorizedAccessException exception)
            {
                LogMessage.Warning("ExcelTargetAdapter.InsertRow: access denied writing the workbook.", exception, ("path", this.filePath), ("key", TargetKeyValue(row)));
                return new WriteReceipt(WriteStatus.Failed, "Insert failed for target key '" + TargetKeyValue(row) + "': " + exception.Message);
            }
        }

        private XLWorkbook LoadOrCreateWorkbook()
        {
            if (File.Exists(this.filePath))
            {
                return new XLWorkbook(this.filePath);
            }

            return new XLWorkbook();
        }

        private List<FieldSchema> LoadSchema()
        {
            List<FieldSchema> fields = new List<FieldSchema>();
            if (!File.Exists(this.filePath))
            {
                return fields;
            }

            using XLWorkbook workbook = new XLWorkbook(this.filePath);
            IXLWorksheet? sheet = workbook.Worksheets.Contains(this.sheetName) ? workbook.Worksheet(this.sheetName) : null;
            if (sheet == null)
            {
                return fields;
            }

            List<string> headers = ReadHeaderRow(sheet);
            for (int i = 0; i < headers.Count; i++)
            {
                fields.Add(new FieldSchema(headers[i], FieldType.String, false, null));
            }

            return fields;
        }

        private static string MissingColumn(List<string> headers, List<string> columns)
        {
            for (int i = 0; i < columns.Count; i++)
            {
                if (headers.IndexOf(columns[i]) < 0)
                {
                    return columns[i];
                }
            }

            return string.Empty;
        }

        private static List<string> ReadHeaderRow(IXLWorksheet sheet)
        {
            List<string> headers = new List<string>();
            IXLCell? lastCell = sheet.Row(1).LastCellUsed();
            if (lastCell == null)
            {
                return headers;
            }

            int lastColumn = lastCell.Address.ColumnNumber;
            for (int column = 1; column <= lastColumn; column++)
            {
                string name = sheet.Cell(1, column).GetString().Trim();
                if (string.IsNullOrWhiteSpace(name))
                {
                    break;
                }

                headers.Add(name);
            }

            return headers;
        }

        private static int RowIndexForKey(IXLWorksheet sheet, int keyIndex, string targetKey)
        {
            int keyColumn = keyIndex + 1;
            foreach (IXLRow row in sheet.RowsUsed().Skip(1))
            {
                IXLCell cell = row.Cell(keyColumn);
                if (cell.IsEmpty())
                {
                    continue;
                }

                string cellValue = cell.GetString();
                if (string.Equals(cellValue, targetKey, StringComparison.Ordinal))
                {
                    return row.RowNumber();
                }
            }

            return -1;
        }

        private void SaveWorkbook(XLWorkbook workbook)
        {
            if (File.Exists(this.filePath))
            {
                workbook.Save();
            }
            else
            {
                workbook.SaveAs(this.filePath);
            }
        }

        private List<string> SelectColumns(JsonObject row)
        {
            List<FieldSchema> fields = LoadSchema();
            List<string> columns = new List<string>();
            if (fields.Count == 0)
            {
                foreach (KeyValuePair<string, JsonNode?> pair in row)
                {
                    columns.Add(pair.Key);
                }

                return columns;
            }

            for (int i = 0; i < fields.Count; i++)
            {
                string name = fields[i].Name;
                if (row.ContainsKey(name))
                {
                    columns.Add(name);
                }
            }

            return columns;
        }

        private static void SetCellValue(IXLCell cell, object? cellValue)
        {
            if (cellValue == null)
            {
                cell.Value = Blank.Value;
            }
            else if (cellValue is string text)
            {
                cell.Value = text;
            }
            else if (cellValue is bool flag)
            {
                cell.Value = flag;
            }
            else if (cellValue is long l)
            {
                cell.Value = l;
            }
            else if (cellValue is int i)
            {
                cell.Value = i;
            }
            else if (cellValue is double d)
            {
                cell.Value = d;
            }
            else if (cellValue is decimal dec)
            {
                cell.Value = dec;
            }
            else if (cellValue is DateTime date)
            {
                cell.Value = date;
            }
            else if (cellValue is byte[] bytes)
            {
                cell.Value = Convert.ToBase64String(bytes);
            }
            else
            {
                cell.Value = XLCellValue.FromObject(cellValue, CultureInfo.InvariantCulture);
            }
        }

        private string TargetKeyValue(JsonObject row)
        {
            if (row.TryGetPropertyValue(this.keyColumnName, out JsonNode? value))
            {
                return FormatNode(value);
            }

            return "<unknown>";
        }

        private static FieldType TypeOf(JsonNode? value)
        {
            if (value is JsonValue jv)
            {
                if (jv.TryGetValue<string>(out _))
                {
                    return FieldType.String;
                }

                if (jv.TryGetValue<bool>(out _))
                {
                    return FieldType.Boolean;
                }

                if (jv.TryGetValue<long>(out _) || jv.TryGetValue<int>(out _))
                {
                    return FieldType.Integer;
                }

                if (jv.TryGetValue<double>(out _) || jv.TryGetValue<decimal>(out _))
                {
                    return FieldType.Decimal;
                }
            }

            if (value is JsonObject || value is JsonArray)
            {
                return FieldType.Json;
            }

            return FieldType.String;
        }

        private WriteReceipt UpsertRow(List<string> columns, JsonObject row)
        {
            try
            {
                using XLWorkbook workbook = LoadOrCreateWorkbook();
                IXLWorksheet sheet = GetOrCreateSheet(workbook, this.sheetName);
                List<string> headers = EnsureHeaderRow(sheet, columns);
                int keyIndex = headers.IndexOf(this.keyColumnName);
                if (keyIndex < 0)
                {
                    return new WriteReceipt(WriteStatus.Failed, "The worksheet does not contain the key column '" + this.keyColumnName + "'.");
                }

                string missing = MissingColumn(headers, columns);
                if (missing.Length > 0)
                {
                    return new WriteReceipt(WriteStatus.Failed, "The worksheet does not contain the column '" + missing + "'.");
                }

                string targetKey = GetStringValue(row[this.keyColumnName]);
                int rowNumber = RowIndexForKey(sheet, keyIndex, targetKey);
                if (rowNumber < 0)
                {
                    rowNumber = GetNextRowNumber(sheet);
                }

                WriteRow(sheet, rowNumber, headers, columns, row);
                SaveWorkbook(workbook);
                return new WriteReceipt(WriteStatus.Applied, "Row upserted.");
            }
            catch (IOException exception)
            {
                LogMessage.Warning("ExcelTargetAdapter.UpsertRow: upsert failed.", exception, ("path", this.filePath), ("key", TargetKeyValue(row)));
                return new WriteReceipt(WriteStatus.Failed, "Upsert failed for target key '" + TargetKeyValue(row) + "': " + exception.Message);
            }
            catch (UnauthorizedAccessException exception)
            {
                LogMessage.Warning("ExcelTargetAdapter.UpsertRow: access denied writing the workbook.", exception, ("path", this.filePath), ("key", TargetKeyValue(row)));
                return new WriteReceipt(WriteStatus.Failed, "Upsert failed for target key '" + TargetKeyValue(row) + "': " + exception.Message);
            }
        }

        private static void WriteRow(IXLWorksheet sheet, int rowNumber, List<string> headers, List<string> columns, JsonObject row)
        {
            for (int i = 0; i < columns.Count; i++)
            {
                string columnName = columns[i];
                int columnIndex = headers.IndexOf(columnName) + 1;
                if (columnIndex < 1)
                {
                    throw new InvalidOperationException("The worksheet does not contain the column '" + columnName + "'.");
                }

                JsonNode? value = row[columnName];
                FieldType type = TypeOf(value);
                object? cellValue = ExcelTypeMap.ToCellValue(value, type, columnName);
                if (cellValue is string text && ExcelTypeMap.IsFormulaUnsafe(text))
                {
                    cellValue = ExcelTypeMap.FormulaSafe(text);
                }

                SetCellValue(sheet.Cell(rowNumber, columnIndex), cellValue);
            }
        }
    }
}
