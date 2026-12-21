// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using AnointedAutomation.Reporting;
using Xunit;

namespace AnointedAutomation.Reporting.Tests
{
    /// <summary>
    /// Tests for <see cref="CsvTableWriter"/> RFC 4180 CSV output.
    /// </summary>
    public class CsvTableWriterTests
    {
        /// <summary>
        /// Commas, embedded quotes and multiline fields are quoted and doubled per RFC 4180, and a test-local
        /// parser recovers the original cells.
        /// </summary>
        [Fact]
        public void Write_CommasQuotesNewlines_RoundTrip()
        {
            ReportDefinition definition = new ReportDefinition(
                new string[] { "category" },
                new ReportColumn[]
                {
                    ReportColumn.Key("category", "Category"),
                    ReportColumn.Aggregate("Note", AggregateKind.Count, null),
                });

            IReadOnlyList<IReadOnlyDictionary<string, object?>> rows = new List<IReadOnlyDictionary<string, object?>>
            {
                new Dictionary<string, object?> { ["category"] = "a,b", ["amount"] = 1m },
                new Dictionary<string, object?> { ["category"] = "say \"hi\"", ["amount"] = 2m },
                new Dictionary<string, object?> { ["category"] = "line1\r\nline2", ["amount"] = 3m },
            };

            ReportTable table = ReportBuilder.Build(definition, rows);

            ReportFormatter formatter = new ReportFormatter(CultureInfo.InvariantCulture, null);
            StringBuilder builder = new StringBuilder();
            using (StringWriter writer = new StringWriter(builder))
            {
                CsvTableWriter.Write(table, formatter, writer);
            }

            string csv = builder.ToString();
            string[] lines = csv.Split(new string[] { "\r\n" }, StringSplitOptions.RemoveEmptyEntries);

            Assert.Equal("Category,Note", lines[0]);

            List<List<string>> parsed = ParseCsv(csv);
            Assert.Equal(4, parsed.Count); // header + 3 rows
            Assert.Equal(new List<string> { "Category", "Note" }, parsed[0]);
            Assert.Equal(new List<string> { "a,b", "1" }, parsed[1]);
            Assert.Equal(new List<string> { "say \"hi\"", "1" }, parsed[2]);
            Assert.Equal(new List<string> { "line1\r\nline2", "1" }, parsed[3]);
        }

        /// <summary>
        /// The header row is written first and the writer is not disposed.
        /// </summary>
        [Fact]
        public void Write_HeaderFirst_WriterNotDisposed()
        {
            ReportDefinition definition = new ReportDefinition(
                new string[] { "category" },
                new ReportColumn[]
                {
                    ReportColumn.Key("category", "Category"),
                });

            IReadOnlyList<IReadOnlyDictionary<string, object?>> rows = new List<IReadOnlyDictionary<string, object?>>
            {
                new Dictionary<string, object?> { ["category"] = "A" },
            };

            ReportTable table = ReportBuilder.Build(definition, rows);
            ReportFormatter formatter = new ReportFormatter(CultureInfo.InvariantCulture, null);
            StringBuilder builder = new StringBuilder();
            StringWriter writer = new StringWriter(builder);

            CsvTableWriter.Write(table, formatter, writer);

            Assert.False(builder.Length == 0);
            Assert.True(CsvStartsWithHeader(builder.ToString()));
            // writer not disposed: can still write
            writer.Write("extra");
            Assert.Contains("extra", builder.ToString());
        }

        /// <summary>
        /// Null arguments throw at the boundary.
        /// </summary>
        [Fact]
        public void Write_NullArguments_Throw()
        {
            ReportTable table = new ReportTable(new List<string>(), new List<IReadOnlyList<object?>>());
            ReportFormatter formatter = new ReportFormatter(CultureInfo.InvariantCulture, null);
            StringWriter writer = new StringWriter();

            Assert.Throws<ArgumentNullException>(() => CsvTableWriter.Write(null!, formatter, writer));
            Assert.Throws<ArgumentNullException>(() => CsvTableWriter.Write(table, null!, writer));
            Assert.Throws<ArgumentNullException>(() => CsvTableWriter.Write(table, formatter, null!));
        }

        private static int AppendPlain(string csv, int index, StringBuilder field, List<string> current, List<List<string>> rows, ref bool inQuotes)
        {
            char ch = csv[index];
            if (ch == '"')
            {
                inQuotes = true;
                return index + 1;
            }

            if (ch == ',')
            {
                FinishCell(current, field);
                return index + 1;
            }

            if (ch == '\r')
            {
                return index + 1;
            }

            if (ch == '\n')
            {
                FinishCell(current, field);
                rows.Add(new List<string>(current));
                current.Clear();
                return index + 1;
            }

            field.Append(ch);
            return index + 1;
        }

        private static int AppendQuoted(string csv, int index, StringBuilder field, ref bool inQuotes)
        {
            char ch = csv[index];
            if (ch != '"')
            {
                field.Append(ch);
                return index + 1;
            }

            if (index + 1 < csv.Length && csv[index + 1] == '"')
            {
                field.Append('"');
                return index + 2;
            }

            inQuotes = false;
            return index + 1;
        }

        private static bool CsvStartsWithHeader(string csv)
        {
            return csv.StartsWith("Category\r\n", StringComparison.Ordinal);
        }

        private static void FinishCell(List<string> current, StringBuilder field)
        {
            current.Add(field.ToString());
            field.Clear();
        }

        private static List<List<string>> ParseCsv(string csv)
        {
            List<List<string>> rows = new List<List<string>>();
            List<string> current = new List<string>();
            StringBuilder field = new StringBuilder();
            bool inQuotes = false;
            int index = 0;
            while (index < csv.Length)
            {
                if (inQuotes)
                {
                    index = AppendQuoted(csv, index, field, ref inQuotes);
                }
                else
                {
                    index = AppendPlain(csv, index, field, current, rows, ref inQuotes);
                }
            }

            if (field.Length > 0 || current.Count > 0)
            {
                FinishCell(current, field);
                rows.Add(current);
            }

            return rows;
        }
    }

    /// <summary>
    /// Tests for the README quick-start example.
    /// </summary>
    public class ReadmeExampleTests
    {
        /// <summary>
        /// The README quick-start example compiles as written and runs: grouping, aggregation, culture
        /// formatting and RFC 4180 CSV output.
        /// </summary>
        [Fact]
        public void ReadmeExample_Compiles_AndRuns()
        {
            IReadOnlyList<IReadOnlyDictionary<string, object?>> rows = new List<IReadOnlyDictionary<string, object?>>
            {
                new Dictionary<string, object?> { ["department"] = "Sales", ["amount"] = 100m },
                new Dictionary<string, object?> { ["department"] = "Sales", ["amount"] = 200m },
                new Dictionary<string, object?> { ["department"] = "Engineering", ["amount"] = 50m },
            };

            ReportDefinition definition = new ReportDefinition(
                new string[] { "department" },
                new ReportColumn[]
                {
                    ReportColumn.Key("department", "Department"),
                    ReportColumn.Aggregate("Total", AggregateKind.Sum, "amount"),
                    ReportColumn.Aggregate("Average", AggregateKind.Average, "amount"),
                });

            ReportTable table = ReportBuilder.Build(definition, rows);

            ReportFormatter formatter = new ReportFormatter(CultureInfo.InvariantCulture, new Dictionary<string, string>());
            using StringWriter writer = new StringWriter();
            CsvTableWriter.Write(table, formatter, writer);
            string csv = writer.ToString();

            Assert.True(csv.Length > 0);
            Assert.Contains("Department", csv);
            Assert.Contains("Sales", csv);
            Assert.Contains("Engineering", csv);
            Assert.Contains("\r\n", csv);
        }
    }
}
