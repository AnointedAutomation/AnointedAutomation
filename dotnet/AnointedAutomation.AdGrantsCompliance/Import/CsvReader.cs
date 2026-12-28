// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.IO;
using AnointedAutomation.ETL;
using AnointedAutomation.Logging;

namespace AnointedAutomation.AdGrantsCompliance.Import
{
    /// <summary>
    /// Reads CSV text as RFC 4180 describes it, in one pass over the stream. Parsing is delegated to the shared
    /// <see cref="CsvRecordReader"/>; this type keeps the AdGrantsCompliance row and exception contract.
    /// </summary>
    public static class CsvReader
    {
        /// <summary>Reads CSV text into rows.</summary>
        /// <param name="reader">The text to read. Not null.</param>
        /// <returns>The rows, each with its 1-based starting line and its cells.</returns>
        /// <exception cref="ArgumentNullException">The reader is null.</exception>
        /// <exception cref="AdGrantsCsvException">A quoted field is never closed, or text follows a closing quote.</exception>
        public static IReadOnlyList<CsvRow> Parse(TextReader reader)
        {
            ArgumentNullException.ThrowIfNull(reader);

            List<CsvRow> rows = new List<CsvRow>();
            try
            {
                foreach (CsvRecord record in CsvRecordReader.Read(reader, new CsvOptions()))
                {
                    if (IsBlankRecord(record))
                    {
                        continue;
                    }
                    rows.Add(new CsvRow(record.PhysicalLine, new List<string>(record.Cells).AsReadOnly()));
                }
            }
            catch (CsvException ex)
            {
                LogMessage.Warning("CsvReader.Parse: malformed CSV input could not be parsed", ex);
                throw new AdGrantsCsvException(ReportType.None, string.Empty, ex.PhysicalLine, ex.Message.Substring(ex.Message.IndexOf(": ", StringComparison.Ordinal) + 2));
            }
            return rows.AsReadOnly();
        }

        private static bool IsBlankRecord(CsvRecord record)
        {
            return record.Cells.Count == 1 && record.Cells[0].Length == 0;
        }
    }
}
