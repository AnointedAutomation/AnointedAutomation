// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Data;
using System.Data.Common;
using System.Globalization;
using System.IO;
using System.Reflection;

namespace AnointedAutomation.ETL
{
    /// <summary>Converts between <see cref="IDataReader"/>/<see cref="DbDataReader"/> and delimited text or typed objects.</summary>
    public static class DataReaderConverter
    {
        /// <summary>Generic converter for an <see cref="IDataReader"/> to a list of objects.</summary>
        public static List<T> ConvertDataReaderToList<T>(IDataReader reader)
        {
            ArgumentNullException.ThrowIfNull(reader);
            List<T> data = new List<T>();
            while (reader.Read())
            {
                data.Add(GetObjectFromDataReader<T>(reader));
            }
            return data;
        }

        /// <summary>Maps the current record of an <see cref="IDataReader"/> onto a new instance of <typeparamref name="T"/>.</summary>
        /// <remarks>A value that cannot be converted to the property type is logged as a warning and the property keeps its default value.</remarks>
        public static T GetObjectFromDataReader<T>(IDataReader reader)
        {
            ArgumentNullException.ThrowIfNull(reader);
            Type type = typeof(T);
            T obj = Activator.CreateInstance<T>();
            string typeName = type.Name;

            for (int i = 0; i < reader.FieldCount; i++)
            {
                string columnName = reader.GetName(i);
                PropertyInfo? prop = type.GetProperty(columnName, BindingFlags.Public | BindingFlags.Instance | BindingFlags.IgnoreCase);
                if (prop == null || !prop.CanWrite)
                {
                    continue;
                }
                DataTableConverter.AssignProperty(obj, prop, reader.GetValue(i), typeName);
            }
            return obj;
        }

        /// <summary>Writes a delimited file from a <see cref="DbDataReader"/>, including a header row.</summary>
        public static void CreateCsvFromDataReader(DbDataReader reader, string csvPath, string delimiter) =>
            CreateCsvFromDataReader((IDataReader)reader, csvPath, delimiter);

        /// <summary>Writes a delimited file from an <see cref="IDataReader"/>, including a header row.</summary>
        public static void CreateCsvFromDataReader(IDataReader reader, string csvPath, string delimiter) =>
            CreateCsvFromDataReader(reader, csvPath, delimiter[0]);

        /// <summary>Writes a delimited file from an <see cref="IDataReader"/>, including a header row.</summary>
        public static void CreateCsvFromDataReader(IDataReader reader, string csvPath, char delimiter)
        {
            ArgumentNullException.ThrowIfNull(reader);
            if (string.IsNullOrWhiteSpace(csvPath))
            {
                throw new ArgumentException("The CSV path must not be empty.", nameof(csvPath));
            }
            CsvOptions options = new CsvOptions { Delimiter = delimiter };
            using StreamWriter writer = new StreamWriter(csvPath, append: false, options.Encoding);
            WriteDataReader(writer, reader, options, includeHeader: true);
        }

        /// <summary>Streams a delimited file from a <see cref="DbDataReader"/> with no header row.</summary>
        public static void CreateCsvFromDataReaderNoHeaders(DbDataReader reader, string csvPath, string delimiter) =>
            CreateCsvFromDataReaderNoHeaders((IDataReader)reader, csvPath, delimiter);

        /// <summary>Streams a delimited file from an <see cref="IDataReader"/> with no header row.</summary>
        public static void CreateCsvFromDataReaderNoHeaders(IDataReader reader, string csvPath, string delimiter) =>
            CreateCsvFromDataReaderNoHeaders(reader, csvPath, delimiter[0]);

        /// <summary>Streams a delimited file from an <see cref="IDataReader"/> with no header row.</summary>
        public static void CreateCsvFromDataReaderNoHeaders(IDataReader reader, string csvPath, char delimiter)
        {
            ArgumentNullException.ThrowIfNull(reader);
            if (string.IsNullOrWhiteSpace(csvPath))
            {
                throw new ArgumentException("The CSV path must not be empty.", nameof(csvPath));
            }
            CsvOptions options = new CsvOptions { Delimiter = delimiter };
            using StreamWriter writer = new StreamWriter(csvPath, append: false, options.Encoding);
            WriteDataReader(writer, reader, options, includeHeader: false);
        }

        /// <summary>Streams a delimited file from a <see cref="DbDataReader"/> (low heap), including a header row.</summary>
        public static void CreateCsvFromDataReaderNoHeap(DbDataReader reader, string csvPath, char delimiter) =>
            CreateCsvFromDataReaderNoHeap((IDataReader)reader, csvPath, delimiter);

        /// <summary>Streams a delimited file from an <see cref="IDataReader"/> (low heap), including a header row.</summary>
        public static void CreateCsvFromDataReaderNoHeap(IDataReader reader, string csvPath, char delimiter) =>
            CreateCsvFromDataReaderNoHeap(reader, csvPath, delimiter.ToString());

        /// <summary>Streams a delimited file from an <see cref="IDataReader"/> (low heap), including a header row.</summary>
        public static void CreateCsvFromDataReaderNoHeap(IDataReader reader, string csvPath, string delimiter)
        {
            ArgumentNullException.ThrowIfNull(reader);
            if (string.IsNullOrWhiteSpace(csvPath))
            {
                throw new ArgumentException("The CSV path must not be empty.", nameof(csvPath));
            }
            if (delimiter.Length != 1)
            {
                throw new ArgumentException("The delimiter must be a single character.", nameof(delimiter));
            }
            CsvOptions options = new CsvOptions { Delimiter = delimiter[0] };
            using StreamWriter writer = new StreamWriter(csvPath, append: false, options.Encoding);
            WriteDataReader(writer, reader, options, includeHeader: true);
        }

        private static void WriteDataReader(StreamWriter writer, IDataReader reader, CsvOptions options, bool includeHeader)
        {
            int fieldCount = reader.FieldCount;
            if (includeHeader)
            {
                WriteHeader(writer, reader, options, fieldCount);
            }

            while (reader.Read())
            {
                WriteRecord(writer, reader, options, fieldCount);
            }
        }

        private static void WriteHeader(StreamWriter writer, IDataReader reader, CsvOptions options, int fieldCount)
        {
            for (int i = 0; i < fieldCount; i++)
            {
                writer.Write(CsvField.Quote(reader.GetName(i), options.Delimiter));
                if (i < fieldCount - 1)
                {
                    writer.Write(options.Delimiter);
                }
            }
            writer.Write(options.LineEnding);
        }

        private static void WriteRecord(StreamWriter writer, IDataReader reader, CsvOptions options, int fieldCount)
        {
            for (int i = 0; i < fieldCount; i++)
            {
                object? value = reader.GetValue(i);
                writer.Write(CsvField.Quote(Convert.ToString(value, CultureInfo.InvariantCulture), options.Delimiter));
                if (i < fieldCount - 1)
                {
                    writer.Write(options.Delimiter);
                }
            }
            writer.Write(options.LineEnding);
        }

    }
}
