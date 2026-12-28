// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.IO;
using AnointedAutomation.ETL;

namespace AnointedAutomation.Reporting
{
    /// <summary>
    /// Writes a <see cref="ReportTable"/> as RFC 4180 CSV to a caller-supplied <see cref="TextWriter"/>.
    /// Cell quoting is delegated to the shared <see cref="AnointedAutomation.ETL.CsvField"/> primitive.
    /// </summary>
    public static class CsvTableWriter
    {
        /// <summary>
        /// Writes the table's header row, then one data row per group, using <paramref name="formatter"/> for each cell.
        /// </summary>
        /// <param name="table">The table to write. Not null.</param>
        /// <param name="formatter">The cell formatter. Not null.</param>
        /// <param name="writer">The text writer to write to. Not null. The writer is not disposed.</param>
        /// <exception cref="ArgumentNullException"><paramref name="table"/>, <paramref name="formatter"/> or <paramref name="writer"/> is null.</exception>
        public static void Write(ReportTable table, ReportFormatter formatter, TextWriter writer)
        {
            if (table == null)
            {
                throw new ArgumentNullException(nameof(table));
            }

            if (formatter == null)
            {
                throw new ArgumentNullException(nameof(formatter));
            }

            if (writer == null)
            {
                throw new ArgumentNullException(nameof(writer));
            }

            WriteHeaderRow(table.Headers, writer);

            for (int rowIndex = 0; rowIndex < table.Rows.Count; rowIndex++)
            {
                IReadOnlyList<object?> row = table.Rows[rowIndex];
                for (int cellIndex = 0; cellIndex < row.Count; cellIndex++)
                {
                    string header = table.Headers[cellIndex];
                    string text = formatter.Format(row[cellIndex], header);
                    writer.Write(QuoteField(text));
                    if (cellIndex < row.Count - 1)
                    {
                        writer.Write(',');
                    }
                }

                writer.Write("\r\n");
            }
        }

        private static string QuoteField(string field)
        {
            return CsvField.Quote(field, ',');
        }

        private static void WriteHeaderRow(IReadOnlyList<string> headers, TextWriter writer)
        {
            for (int cellIndex = 0; cellIndex < headers.Count; cellIndex++)
            {
                string header = headers[cellIndex];
                writer.Write(QuoteField(header));
                if (cellIndex < headers.Count - 1)
                {
                    writer.Write(',');
                }
            }

            writer.Write("\r\n");
        }
    }
}
