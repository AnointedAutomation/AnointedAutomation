// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json.Nodes;
using System.Threading;
using System.Threading.Tasks;
using AnointedAutomation.ETL;
using AnointedAutomation.Logging;
using ClosedXML.Excel;

namespace AnointedAutomation.Adapter.Excel
{
    /// <summary>A read-only Excel workbook source adapter. Reads selected visible sheets/ranges without executing
    /// formulas or external links, preserves leading zeros and date/decimal semantics, and rejects malformed headers.</summary>
    public sealed class ExcelSourceAdapter : ISourceAdapter
    {
        private readonly bool hasHeaderRow;
        private readonly string filePath;
        private readonly string? rangeAddress;
        private readonly string? sheetName;

        /// <summary>Creates a read-only Excel source adapter.</summary>
        /// <param name="filePath">Path to an .xlsx workbook.</param>
        /// <param name="sheetName">Worksheet name, or null to use the first visible worksheet.</param>
        /// <param name="rangeAddress">A1-style range, or null to use the used range.</param>
        /// <param name="hasHeaderRow">Whether the first row contains column names.</param>
        /// <param name="allowedRoot">Optional directory that must contain the workbook; paths outside it are rejected.</param>
        public ExcelSourceAdapter(string filePath, string? sheetName = null, string? rangeAddress = null, bool hasHeaderRow = true, string? allowedRoot = null)
        {
            if (string.IsNullOrWhiteSpace(filePath))
            {
                throw new ArgumentException("The file path must not be empty.", nameof(filePath));
            }

            if (sheetName != null && !ExcelTypeMap.IsValidSheetName(sheetName))
            {
                throw new ArgumentException("The worksheet name '" + sheetName + "' is not a valid Excel sheet name.", nameof(sheetName));
            }

            string extension = Path.GetExtension(filePath);
            if (!string.Equals(extension, ".xlsx", StringComparison.OrdinalIgnoreCase))
            {
                throw new NotSupportedException("Only .xlsx workbooks are supported; macros and binary formats are not read.");
            }

            if (allowedRoot != null)
            {
                ExcelTypeMap.EnsureWithinRoot(filePath, allowedRoot);
            }

            if (!File.Exists(filePath))
            {
                throw new FileNotFoundException("The Excel workbook was not found.", filePath);
            }

            this.hasHeaderRow = hasHeaderRow;
            this.filePath = filePath;
            this.rangeAddress = rangeAddress;
            this.sheetName = sheetName;
        }

        /// <summary>Gets capabilities: read only, readback supported, no writes or transactions.</summary>
        public ProviderCapabilities Capabilities
        {
            get
            {
                return new ProviderCapabilities(canRead: true, canWrite: false, canUpsert: false, canReadBack: true, supportsTransactions: false);
            }
        }

        /// <summary>Gets the provider name.</summary>
        public string Name
        {
            get { return "Excel"; }
        }

        /// <summary>Gets the discovered source schema.</summary>
        public Task<DataSchema> DiscoverSchemaAsync(CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            return Task.FromResult<DataSchema>(LoadSchema());
        }

        /// <summary>Gets a stable fingerprint of the workbook, sheet and schema.</summary>
        public Task<string> GetFingerprintAsync(CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            return Task.FromResult<string>(ComputeFingerprint());
        }

        /// <summary>Reads all data rows from the selected sheet/range.</summary>
        public IAsyncEnumerable<SourceRecord> ReadAsync(CancellationToken cancellationToken)
        {
            return ReadRowsAsync(cancellationToken);
        }

        private static FieldType ClassifyInferredType(bool text, bool dateTime, bool boolean, bool numeric, bool fractional, out bool inferred)
        {
            if (text)
            {
                inferred = true;
                return FieldType.String;
            }

            if (dateTime)
            {
                inferred = true;
                return FieldType.DateTimeUtc;
            }

            if (boolean)
            {
                inferred = true;
                return FieldType.Boolean;
            }

            if (numeric)
            {
                inferred = true;
                return fractional ? FieldType.Decimal : FieldType.Integer;
            }

            inferred = false;
            return FieldType.String;
        }

        private static string[] ColumnNames(List<string> headers, int firstColumn, int lastColumn, bool hasHeaderRow)
        {
            string[] names = new string[lastColumn - firstColumn + 1];
            for (int column = firstColumn; column <= lastColumn; column++)
            {
                int offset = column - firstColumn;
                names[offset] = hasHeaderRow ? headers[offset] : "Column" + (offset + 1);
            }

            return names;
        }

        private string ComputeFingerprint()
        {
            StringBuilder sb = new StringBuilder();
            sb.Append(this.filePath);
            sb.Append('|');
            sb.Append(this.sheetName == null ? string.Empty : this.sheetName);
            sb.Append('|');
            sb.Append(this.rangeAddress == null ? string.Empty : this.rangeAddress);
            sb.Append('|');
            sb.Append(FileSize(this.filePath));
            return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(sb.ToString())));
        }

        private static long FileSize(string path)
        {
            try
            {
                return new FileInfo(path).Length;
            }
            catch (IOException exception)
            {
                LogMessage.Warning("ExcelSourceAdapter.FileSize: unable to read file size.", exception, ("path", path));
                throw new InvalidOperationException("Unable to read file size for '" + path + "'.", exception);
            }
            catch (UnauthorizedAccessException exception)
            {
                LogMessage.Warning("ExcelSourceAdapter.FileSize: access denied reading file size.", exception, ("path", path));
                throw new InvalidOperationException("Access denied reading file size for '" + path + "'.", exception);
            }
        }

        private static FieldType InferColumnType(IXLWorksheet sheet, int firstDataRow, int columnIndex, int lastRow)
        {
            SampleFlags flags = new SampleFlags();
            int sampled = 0;
            for (int row = firstDataRow; row <= lastRow && sampled < 50; row++)
            {
                IXLCell cell = sheet.Cell(row, columnIndex);
                if (cell.IsEmpty())
                {
                    continue;
                }

                flags.Observe(cell);
                sampled++;
            }

            FieldType result = ClassifyInferredType(flags.text, flags.dateTime, flags.boolean, flags.numeric, flags.fractional, out bool inferred);
            return inferred ? result : FieldType.String;
        }

        private DataSchema LoadSchema()
        {
            using XLWorkbook workbook = new XLWorkbook(this.filePath);
            IXLWorksheet sheet = ResolveSheet(workbook);
            IXLRange range = ResolveRange(sheet);
            int firstRow = range.FirstRow().RowNumber();
            int firstColumn = range.FirstColumn().ColumnNumber();
            int lastRow = range.LastRow().RowNumber();
            int lastColumn = range.LastColumn().ColumnNumber();

            List<FieldSchema> fields = new List<FieldSchema>();
            if (this.hasHeaderRow)
            {
                List<string> headers = ReadHeaders(sheet, range, firstRow);
                for (int i = 0; i < headers.Count; i++)
                {
                    FieldType type = InferColumnType(sheet, firstRow + 1, firstColumn + i, lastRow);
                    fields.Add(new FieldSchema(headers[i], type, false, type == FieldType.Decimal ? ExcelTypeMap.DecimalScale : null));
                }
            }
            else
            {
                for (int column = firstColumn; column <= lastColumn; column++)
                {
                    FieldType type = InferColumnType(sheet, firstRow, column, lastRow);
                    fields.Add(new FieldSchema("Column" + (column - firstColumn + 1), type, false, type == FieldType.Decimal ? ExcelTypeMap.DecimalScale : null));
                }
            }

            return new DataSchema(sheet.Name, (IReadOnlyList<FieldSchema>)fields);
        }

        private static string NormalizeHeader(string value)
        {
            return value.Trim();
        }

        private static List<string> ReadHeaders(IXLWorksheet sheet, IXLRange range, int headerRow)
        {
            int firstColumn = range.FirstColumn().ColumnNumber();
            int lastColumn = range.LastColumn().ColumnNumber();
            List<string> headers = new List<string>();
            HashSet<string> seen = new HashSet<string>(StringComparer.Ordinal);
            for (int column = firstColumn; column <= lastColumn; column++)
            {
                IXLCell cell = sheet.Cell(headerRow, column);
                if (cell.IsMerged() && cell.MergedRange().ColumnCount() > 1)
                {
                    throw new InvalidOperationException("The header row contains a merged cell at '" + cell.Address + "'; merged headers are not supported.");
                }

                string name = NormalizeHeader(cell.GetString());
                if (string.IsNullOrWhiteSpace(name))
                {
                    throw new InvalidOperationException("The header row contains an empty column name.");
                }

                if (!seen.Add(name))
                {
                    throw new InvalidOperationException("The header row contains a duplicate column name '" + name + "'.");
                }

                headers.Add(name);
            }

            if (headers.Count == 0)
            {
                throw new InvalidOperationException("The header row contains no columns.");
            }

            return headers;
        }

        private static JsonObject? ReadRowData(IXLWorksheet sheet, int[] columns, string[] names, List<FieldType> types, int row)
        {
            JsonObject data = new JsonObject();
            bool hasValue = false;
            for (int i = 0; i < columns.Length; i++)
            {
                object? raw = ExcelTypeMap.ReadCellObject(sheet.Cell(row, columns[i]));
                if (raw != null)
                {
                    hasValue = true;
                    data[names[i]] = ExcelTypeMap.ToJsonNode(raw, types[i], names[i]);
                }
                else
                {
                    data[names[i]] = null;
                }
            }

            return hasValue ? data : null;
        }

        private async IAsyncEnumerable<SourceRecord> ReadRowsAsync([System.Runtime.CompilerServices.EnumeratorCancellation] CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            using XLWorkbook workbook = new XLWorkbook(this.filePath);
            IXLWorksheet sheet = ResolveSheet(workbook);
            IXLRange range = ResolveRange(sheet);
            int firstRow = range.FirstRow().RowNumber();
            int firstColumn = range.FirstColumn().ColumnNumber();
            int lastRow = range.LastRow().RowNumber();
            int lastColumn = range.LastColumn().ColumnNumber();
            int firstDataRow = this.hasHeaderRow ? firstRow + 1 : firstRow;
            List<string> headers = this.hasHeaderRow ? ReadHeaders(sheet, range, firstRow) : new List<string>();
            string[] names = ColumnNames(headers, firstColumn, lastColumn, this.hasHeaderRow);
            int[] columns = Enumerable.Range(firstColumn, lastColumn - firstColumn + 1).ToArray();
            List<FieldType> columnTypes = new List<FieldType>();
            for (int column = firstColumn; column <= lastColumn; column++)
            {
                columnTypes.Add(InferColumnType(sheet, firstDataRow, column, lastRow));
            }

            long rowIndex = 0;
            for (int row = firstDataRow; row <= lastRow; row++)
            {
                cancellationToken.ThrowIfCancellationRequested();
                JsonObject? data = ReadRowData(sheet, columns, names, columnTypes, row);
                if (data == null)
                {
                    continue;
                }

                rowIndex++;
                yield return new SourceRecord(rowIndex.ToString(CultureInfo.InvariantCulture), data);
            }
        }

        private IXLRange ResolveRange(IXLWorksheet sheet)
        {
            IXLRange? range = this.rangeAddress != null ? sheet.Range(this.rangeAddress) : sheet.RangeUsed();
            if (range == null || range.RowCount() == 0 || range.ColumnCount() == 0)
            {
                throw new InvalidOperationException("The worksheet '" + sheet.Name + "' contains no data.");
            }

            return range;
        }

        private IXLWorksheet ResolveSheet(XLWorkbook workbook)
        {
            IXLWorksheet? sheet;
            if (this.sheetName != null)
            {
                if (!workbook.Worksheets.Contains(this.sheetName))
                {
                    throw WorksheetNotFound(this.sheetName);
                }

                sheet = workbook.Worksheet(this.sheetName);
                if (sheet == null)
                {
                    throw WorksheetNotFound(this.sheetName);
                }
            }
            else
            {
                sheet = workbook.Worksheets.FirstOrDefault(candidate => candidate.Visibility == XLWorksheetVisibility.Visible);
                if (sheet == null)
                {
                    throw new InvalidOperationException("The workbook contains no visible worksheet.");
                }
            }

            if (sheet.Visibility != XLWorksheetVisibility.Visible)
            {
                throw new InvalidOperationException("The worksheet '" + sheet.Name + "' is hidden and is not read.");
            }

            return sheet;
        }

        private static InvalidOperationException WorksheetNotFound(string sheetName)
        {
            return new InvalidOperationException("The worksheet '" + sheetName + "' was not found.");
        }

        private sealed class SampleFlags
        {
            public bool boolean;
            public bool dateTime;
            public bool fractional;
            public bool numeric;
            public bool text;

            public void Observe(IXLCell cell)
            {
                if (!string.IsNullOrEmpty(cell.FormulaA1))
                {
                    this.text = true;
                    return;
                }

                XLCellValue value = cell.Value;
                switch (value.Type)
                {
                    case XLDataType.Text:
                    case XLDataType.TimeSpan:
                        this.text = true;
                        break;
                    case XLDataType.Number:
                        this.numeric = true;
                        if (Math.Abs(value.GetNumber() - Math.Truncate(value.GetNumber())) > 1e-9)
                        {
                            this.fractional = true;
                        }

                        break;
                    case XLDataType.DateTime:
                        this.dateTime = true;
                        break;
                    case XLDataType.Boolean:
                        this.boolean = true;
                        break;
                    case XLDataType.Error:
                        throw new InvalidOperationException("Cell '" + cell.Address + "' contains an error value.");
                    default:
                        break;
                }
            }
        }
    }
}
