// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using AnointedAutomation.Logging;

namespace AnointedAutomation.ETL
{
    /// <summary>Converts between <see cref="DataTable"/>, delimited text and typed objects.</summary>
    public static class DataTableConverter
    {
        private const string CsvPathEmpty = "The CSV path must not be empty.";

        /// <summary>Reads a delimited file from a path into a <see cref="DataTable"/>, preserving exact header text and cell values.</summary>
        /// <param name="path">The file path. Not null or blank.</param>
        /// <param name="delimiter">The column delimiter.</param>
        /// <exception cref="ArgumentException"><paramref name="path"/> is null or blank.</exception>
        /// <exception cref="CsvException">A row's cell count does not match the header, or a header is empty or duplicated.</exception>
        public static DataTable ConvertCSVtoDataTable(string path, char delimiter)
        {
            if (string.IsNullOrWhiteSpace(path))
            {
                throw new ArgumentException("The file path must not be empty.", nameof(path));
            }
            using StreamReader streamReader = new StreamReader(path);
            return ReadDataTable(streamReader, delimiter);
        }

        /// <summary>Reads delimited data from a stream into a <see cref="DataTable"/>, preserving exact header text and cell values.</summary>
        /// <param name="csvStream">The stream. Not null.</param>
        /// <param name="delimiter">The column delimiter.</param>
        /// <exception cref="ArgumentNullException"><paramref name="csvStream"/> is null.</exception>
        public static DataTable ConvertCSVtoDataTable(Stream csvStream, char delimiter)
        {
            ArgumentNullException.ThrowIfNull(csvStream);
            using StreamReader streamReader = new StreamReader(csvStream, System.Text.Encoding.UTF8, detectEncodingFromByteOrderMarks: true, bufferSize: 1024, leaveOpen: false);
            return ReadDataTable(streamReader, delimiter);
        }

        /// <summary>Writes a delimited file from a <see cref="DataTable"/>, including a header row.</summary>
        public static void CreateCsvFromDataTable(DataTable dataTable, string csvPath, string delimiter) =>
            CreateCsvFromDataTable(dataTable, csvPath, delimiter[0]);

        /// <summary>Writes a delimited file from a <see cref="DataTable"/>, including a header row.</summary>
        public static void CreateCsvFromDataTable(DataTable dataTable, string csvPath, char delimiter)
        {
            ArgumentNullException.ThrowIfNull(dataTable);
            if (string.IsNullOrWhiteSpace(csvPath))
            {
                throw new ArgumentException(CsvPathEmpty, nameof(csvPath));
            }
            CsvOptions options = new CsvOptions { Delimiter = delimiter };
            using StreamWriter writer = new StreamWriter(csvPath, append: false, options.Encoding);
            WriteDataTable(writer, dataTable, options, includeHeader: true);
        }

        /// <summary>Writes a delimited file from a <see cref="DataTable"/> with no header row.</summary>
        public static void CreateCsvFromDataTableNoHeaders(DataTable dataTable, string csvPath, string delimiter) =>
            CreateCsvFromDataTableNoHeaders(dataTable, csvPath, delimiter[0]);

        /// <summary>Writes a delimited file from a <see cref="DataTable"/> with no header row.</summary>
        public static void CreateCsvFromDataTableNoHeaders(DataTable dataTable, string csvPath, char delimiter)
        {
            ArgumentNullException.ThrowIfNull(dataTable);
            if (string.IsNullOrWhiteSpace(csvPath))
            {
                throw new ArgumentException(CsvPathEmpty, nameof(csvPath));
            }
            CsvOptions options = new CsvOptions { Delimiter = delimiter };
            using StreamWriter writer = new StreamWriter(csvPath, append: false, options.Encoding);
            WriteDataTable(writer, dataTable, options, includeHeader: false);
        }

        /// <summary>Writes a delimited file from a <see cref="DataTable"/> (low heap), including a header row. Rows are streamed; the full table is not accumulated.</summary>
        public static void CreateCsvFromDataTableNoHeap(DataTable dataTable, string csvPath, char delimiter) =>
            CreateCsvFromDataTableNoHeap(dataTable, csvPath, delimiter.ToString());

        /// <summary>Writes a delimited file from a <see cref="DataTable"/> (low heap), including a header row. Rows are streamed; the full table is not accumulated.</summary>
        public static void CreateCsvFromDataTableNoHeap(DataTable dataTable, string csvPath, string delimiter)
        {
            ArgumentNullException.ThrowIfNull(dataTable);
            if (string.IsNullOrWhiteSpace(csvPath))
            {
                throw new ArgumentException(CsvPathEmpty, nameof(csvPath));
            }
            if (delimiter.Length != 1)
            {
                throw new ArgumentException("The delimiter must be a single character.", nameof(delimiter));
            }
            CsvOptions options = new CsvOptions { Delimiter = delimiter[0] };
            using StreamWriter writer = new StreamWriter(csvPath, append: false, options.Encoding);
            WriteDataTable(writer, dataTable, options, includeHeader: true);
        }

        /// <summary>Writes a delimited file from a list of objects, including a header row.</summary>
        public static void CreateCsvFromList<T>(IEnumerable<T> data, string csvPath, string delimiter) =>
            CreateCsvFromListNoHeap(data, csvPath, delimiter[0]);

        /// <summary>Streams a delimited file from a list of objects (low heap) with no header row.</summary>
        public static void CreateCsvFromListNoHeaders<T>(IEnumerable<T> data, string csvPath, string delimiter)
        {
            ArgumentNullException.ThrowIfNull(data);
            if (string.IsNullOrWhiteSpace(csvPath))
            {
                throw new ArgumentException(CsvPathEmpty, nameof(csvPath));
            }
            CsvOptions options = new CsvOptions { Delimiter = delimiter[0] };
            PropertyDescriptorCollection props = TypeDescriptor.GetProperties(typeof(T));
            using StreamWriter writer = new StreamWriter(csvPath, append: false, options.Encoding);
            foreach (T item in data)
            {
                writer.Write(string.Join(delimiter, props.Cast<PropertyDescriptor>().Select(p => CsvField.Quote(Convert.ToString(p.GetValue(item), CultureInfo.InvariantCulture), options.Delimiter))));
                writer.Write(options.LineEnding);
            }
        }

        /// <summary>Streams a delimited file from a list of objects (low heap), including a header row.</summary>
        public static void CreateCsvFromListNoHeap<T>(IEnumerable<T> data, string csvPath, char delimiter)
        {
            ArgumentNullException.ThrowIfNull(data);
            if (string.IsNullOrWhiteSpace(csvPath))
            {
                throw new ArgumentException(CsvPathEmpty, nameof(csvPath));
            }
            CsvOptions options = new CsvOptions { Delimiter = delimiter };
            PropertyDescriptorCollection props = TypeDescriptor.GetProperties(typeof(T));
            using StreamWriter writer = new StreamWriter(csvPath, append: false, options.Encoding);
            writer.Write(string.Join(delimiter, props.Cast<PropertyDescriptor>().Select(p => p.Name)));
            writer.Write(options.LineEnding);
            foreach (T item in data)
            {
                writer.Write(string.Join(delimiter, props.Cast<PropertyDescriptor>().Select(p => CsvField.Quote(Convert.ToString(p.GetValue(item), CultureInfo.InvariantCulture), options.Delimiter))));
                writer.Write(options.LineEnding);
            }
        }

        /// <summary>Converts a <see cref="DataTable"/> into delimited lines. The first line is the header.</summary>
        public static List<string> ConvertDataTableToListString(DataTable dataTable, string delimiter)
        {
            ArgumentNullException.ThrowIfNull(dataTable);
            if (string.IsNullOrWhiteSpace(delimiter))
            {
                throw new ArgumentException("The delimiter must not be empty.", nameof(delimiter));
            }

            List<string> lines = new List<string>();
            string[] columnNames = dataTable.Columns.Cast<DataColumn>().Select(column => column.ColumnName).ToArray();
            lines.Add(string.Join(delimiter, columnNames));

            foreach (DataRow row in dataTable.Rows)
            {
                lines.Add(string.Join(delimiter, row.ItemArray.Select(val => CsvField.Quote(Convert.ToString(val), delimiter[0]))));
            }
            return lines;
        }

        /// <summary>Converts a list of objects to a <see cref="DataTable"/>.</summary>
        public static DataTable ConvertListToDataTable<T>(IList<T> data)
        {
            ArgumentNullException.ThrowIfNull(data);
            PropertyDescriptorCollection props = TypeDescriptor.GetProperties(typeof(T));
            DataTable table = new DataTable();
            for (int i = 0; i < props.Count; i++)
            {
                PropertyDescriptor prop = props[i];
                table.Columns.Add(prop.Name, prop.PropertyType);
            }
            object?[] values = new object?[props.Count];
            foreach (T item in data)
            {
                for (int i = 0; i < values.Length; i++)
                {
                    values[i] = props[i].GetValue(item);
                }
                table.Rows.Add(values);
            }
            return table;
        }

        /// <summary>Converts a <see cref="DataTable"/> to a list of objects, preserving row order.</summary>
        public static List<T> ConvertDataTableToList<T>(DataTable dataTable)
        {
            ArgumentNullException.ThrowIfNull(dataTable);
            List<T> data = new List<T>();
            foreach (DataRow row in dataTable.Rows)
            {
                data.Add(GetObjectFromDataRow<T>(row));
            }
            return data;
        }

        /// <summary>Maps a <see cref="DataRow"/> onto a new instance of <typeparamref name="T"/> by matching column names to writable properties.</summary>
        /// <remarks>A value that cannot be converted to the property type is logged as a warning and the property keeps its default value.</remarks>
        public static T GetObjectFromDataRow<T>(DataRow dataRow)
        {
            ArgumentNullException.ThrowIfNull(dataRow);
            Type type = typeof(T);
            T obj = Activator.CreateInstance<T>();
            string typeName = type.Name;
            foreach (DataColumn column in dataRow.Table.Columns)
            {
                foreach (PropertyInfo prop in type.GetProperties())
                {
                    if (!prop.CanWrite || !prop.Name.Equals(column.ColumnName, StringComparison.Ordinal))
                    {
                        continue;
                    }
                    AssignProperty(obj, prop, dataRow[column.ColumnName], typeName);
                }
            }
            return obj;
        }

        private static DataTable ReadDataTable(TextReader reader, char delimiter)
        {
            CsvOptions options = new CsvOptions { Delimiter = delimiter };
            DataTable dataTable = new DataTable();
            using IEnumerator<CsvRecord> enumerator = CsvRecordReader.Read(reader, options).GetEnumerator();
            if (!enumerator.MoveNext())
            {
                return dataTable;
            }

            CsvRecord header = enumerator.Current;
            HashSet<string> seenHeaders = new HashSet<string>(StringComparer.Ordinal);
            foreach (string headerName in header.Cells)
            {
                if (string.IsNullOrWhiteSpace(headerName))
                {
                    throw new CsvException(header.LogicalRow, header.PhysicalLine, "An empty header is not allowed.");
                }
                if (!seenHeaders.Add(headerName))
                {
                    throw new CsvException(header.LogicalRow, header.PhysicalLine, "A duplicate header '" + headerName + "' is not allowed.");
                }
                dataTable.Columns.Add(headerName, typeof(string));
            }

            int expected = header.Cells.Count;
            options.ExpectedCellCount = expected;
            while (enumerator.MoveNext())
            {
                CsvRecord record = enumerator.Current;
                DataRow row = dataTable.NewRow();
                for (int j = 0; j < expected; j++)
                {
                    row[j] = record.Cells[j];
                }
                dataTable.Rows.Add(row);
            }
            return dataTable;
        }

        private static void WriteDataTable(StreamWriter writer, DataTable dataTable, CsvOptions options, bool includeHeader)
        {
            int columnCount = dataTable.Columns.Count;
            if (includeHeader)
            {
                for (int i = 0; i < columnCount; i++)
                {
                    writer.Write(CsvField.Quote(dataTable.Columns[i].ColumnName, options.Delimiter));
                    if (i < columnCount - 1)
                    {
                        writer.Write(options.Delimiter);
                    }
                }
                writer.Write(options.LineEnding);
            }

            int rowCount = dataTable.Rows.Count;
            for (int i = 0; i < rowCount; i++)
            {
                DataRow row = dataTable.Rows[i];
                for (int j = 0; j < columnCount; j++)
                {
                    writer.Write(CsvField.Quote(Convert.ToString(row[j], CultureInfo.InvariantCulture), options.Delimiter));
                    if (j < columnCount - 1)
                    {
                        writer.Write(options.Delimiter);
                    }
                }
                writer.Write(options.LineEnding);
            }
        }

        internal static void AssignProperty<T>(T obj, PropertyInfo prop, object? value, string declaringType)
        {
            if (value == null || value == DBNull.Value)
            {
                prop.SetValue(obj, null);
                return;
            }

            string? asString = value.ToString();

            if (prop.PropertyType == typeof(DateOnly))
            {
                if (DateOnly.TryParse(asString, CultureInfo.InvariantCulture, DateTimeStyles.None, out DateOnly parsedDateOnly))
                {
                    prop.SetValue(obj, parsedDateOnly);
                }
                else
                {
                    LogMessage.Warning($"ETL.AssignProperty: {declaringType}.{prop.Name} could not take a value as {prop.PropertyType.Name}; set to default");
                    prop.SetValue(obj, default(DateOnly));
                }
                return;
            }

            if (prop.PropertyType == typeof(DateTime))
            {
                if (DateTime.TryParse(asString, CultureInfo.InvariantCulture, DateTimeStyles.None, out DateTime parsedDateTime))
                {
                    prop.SetValue(obj, parsedDateTime);
                }
                else
                {
                    LogMessage.Warning($"ETL.AssignProperty: {declaringType}.{prop.Name} could not take a value as {prop.PropertyType.Name}; set to default");
                    prop.SetValue(obj, default(DateTime));
                }
                return;
            }

            try
            {
                prop.SetValue(obj, Convert.ChangeType(value, prop.PropertyType, CultureInfo.InvariantCulture));
            }
            catch (Exception ex) when (ex is InvalidCastException or FormatException or OverflowException or ArgumentException)
            {
                LogMessage.Warning($"ETL.AssignProperty: {declaringType}.{prop.Name} could not take a value as {prop.PropertyType.Name}; set to null", ex);
                prop.SetValue(obj, null);
            }
        }
    }
}
