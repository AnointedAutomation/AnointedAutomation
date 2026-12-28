// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.IO;
using System.Threading;
using System.Threading.Tasks;

namespace AnointedAutomation.ETL
{
    /// <summary>A streaming RFC 4180 record writer to a caller-owned <see cref="TextWriter"/> or stream.</summary>
    public static class CsvRecordWriter
    {
        private static readonly char[] FormulaStarters = { '=', '+', '-', '@' };

        /// <summary>Writes the header record, then one row per record, to <paramref name="writer"/>. The writer is not disposed.</summary>
        /// <param name="writer">The text writer to write to. Not null. The writer is not disposed.</param>
        /// <param name="records">The records, in order. Not null.</param>
        /// <param name="options">The formatting options. Default RFC 4180 options.</param>
        /// <exception cref="ArgumentNullException"><paramref name="writer"/> or <paramref name="records"/> is null.</exception>
        public static void Write(TextWriter writer, IEnumerable<CsvRecord> records, CsvOptions? options = null)
        {
            ArgumentNullException.ThrowIfNull(writer);
            ArgumentNullException.ThrowIfNull(records);
            CsvOptions? resolved = options;
            if (resolved == null)
            {
                resolved = new CsvOptions();
            }
            bool first = true;
            foreach (CsvRecord record in records)
            {
                WriteRecord(writer, record, resolved, first);
                first = false;
            }
        }

        /// <summary>Writes the records to a new file at <paramref name="path"/>, overwriting any existing file.</summary>
        /// <param name="path">The destination file path. Not null or blank.</param>
        /// <param name="records">The records, in order. Not null.</param>
        /// <param name="options">The formatting options. Default RFC 4180 options.</param>
        public static void Write(string path, IEnumerable<CsvRecord> records, CsvOptions? options = null)
        {
            if (string.IsNullOrWhiteSpace(path))
            {
                throw new ArgumentException("The destination path must not be empty.", nameof(path));
            }
            ArgumentNullException.ThrowIfNull(records);
            CsvOptions? resolved = options;
            if (resolved == null)
            {
                resolved = new CsvOptions();
            }
            using StreamWriter writer = new StreamWriter(path, append: false, resolved.Encoding);
            Write(writer, records, resolved);
        }

        /// <summary>Asynchronously writes the header record, then one row per record, to <paramref name="writer"/>. The writer is not disposed.</summary>
        /// <param name="writer">The text writer to write to. Not null. The writer is not disposed.</param>
        /// <param name="records">The records, in order. Not null.</param>
        /// <param name="options">The formatting options. Default RFC 4180 options.</param>
        /// <param name="cancellationToken">Cancellation token.</param>
        /// <exception cref="ArgumentNullException"><paramref name="writer"/> or <paramref name="records"/> is null.</exception>
        public static async Task WriteAsync(TextWriter writer, IAsyncEnumerable<CsvRecord> records, CsvOptions? options = null, CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(writer);
            ArgumentNullException.ThrowIfNull(records);
            CsvOptions? resolved = options;
            if (resolved == null)
            {
                resolved = new CsvOptions();
            }
            bool first = true;
            await foreach (CsvRecord record in records.WithCancellation(cancellationToken).ConfigureAwait(false))
            {
                WriteRecord(writer, record, resolved, first);
                first = false;
            }
        }

        /// <summary>Publishes a new file atomically: writes to a temporary file next to <paramref name="destinationPath"/>, then moves it into place.</summary>
        /// <param name="destinationPath">The final file path. Not null or blank.</param>
        /// <param name="records">The records, in order. Not null.</param>
        /// <param name="options">The formatting options. Default RFC 4180 options.</param>
        public static void PublishNewFile(string destinationPath, IEnumerable<CsvRecord> records, CsvOptions? options = null)
        {
            if (string.IsNullOrWhiteSpace(destinationPath))
            {
                throw new ArgumentException("The destination path must not be empty.", nameof(destinationPath));
            }
            ArgumentNullException.ThrowIfNull(records);
            CsvOptions? resolved = options;
            if (resolved == null)
            {
                resolved = new CsvOptions();
            }

            string? directory = Path.GetDirectoryName(destinationPath);
            if (string.IsNullOrEmpty(directory))
            {
                directory = ".";
            }
            string tempPath = Path.Combine(directory, ".etl-tmp-" + Guid.NewGuid().ToString("N") + ".csv");
            try
            {
                using StreamWriter writer = new StreamWriter(tempPath, append: false, resolved.Encoding);
                Write(writer, records, resolved);
                File.Move(tempPath, destinationPath, overwrite: true);
            }
            finally
            {
                if (File.Exists(tempPath))
                {
                    File.Delete(tempPath);
                }
            }
        }

        private static void WriteRecord(TextWriter writer, CsvRecord record, CsvOptions options, bool first)
        {
            if (!first)
            {
                writer.Write(options.LineEnding);
            }
            for (int cellIndex = 0; cellIndex < record.Cells.Count; cellIndex++)
            {
                string value = record.Cells[cellIndex];
                if (options.SpreadsheetSafe && IsFormulaStarter(value))
                {
                    value = "'" + value;
                }
                writer.Write(CsvField.Quote(value, options.Delimiter));
                if (cellIndex < record.Cells.Count - 1)
                {
                    writer.Write(options.Delimiter);
                }
            }
            writer.Write(options.LineEnding);
        }

        private static bool IsFormulaStarter(string value) => value.Length > 0 && Array.IndexOf(FormulaStarters, value[0]) >= 0;
    }
}
