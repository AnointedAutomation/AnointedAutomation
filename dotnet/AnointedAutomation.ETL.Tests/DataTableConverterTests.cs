// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Data;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using AnointedAutomation.Logging;
using Xunit;

namespace AnointedAutomation.ETL.Tests
{

    public class DataTableConverterTests
    {
        [Fact]
        public void ConvertCSVtoDataTable_RoundTrip_PreservesLeadingZerosAndUnicode()
        {
            string dir = Path.Combine(Path.GetTempPath(), "etl-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(dir);
            string path = Path.Combine(dir, "data.csv");
            try
            {
                DataTable table = new DataTable();
                table.Columns.Add("id");
                table.Columns.Add("name");
                table.Columns.Add("note");
                table.Rows.Add("00123", "Jésus", "line1\r\nline2");
                table.Rows.Add("0002", "München", "he said \"hi\"");

                DataTableConverter.CreateCsvFromDataTable(table, path, ',');
                DataTable roundTrip = DataTableConverter.ConvertCSVtoDataTable(path, ',');

                Assert.Equal(2, roundTrip.Rows.Count);
                Assert.Equal("00123", roundTrip.Rows[0]["id"]);
                Assert.Equal("Jésus", roundTrip.Rows[0]["name"]);
                Assert.Equal("line1\r\nline2", roundTrip.Rows[0]["note"]);
                Assert.Equal("0002", roundTrip.Rows[1]["id"]);
                Assert.Equal("München", roundTrip.Rows[1]["name"]);
            }
            finally
            {
                if (Directory.Exists(dir))
                {
                    Directory.Delete(dir, true);
                }
            }
        }

        [Fact]
        public void ConvertCSVtoDataTable_RejectsDuplicateAndEmptyHeaders()
        {
            CsvException dup = Assert.Throws<CsvException>(() => DataTableConverter.ConvertCSVtoDataTable(new MemoryStream(Encoding.UTF8.GetBytes("a,a\r\n1,2\r\n")), ','));
            Assert.Contains("duplicate header", dup.Message, StringComparison.OrdinalIgnoreCase);
            CsvException empty = Assert.Throws<CsvException>(() => DataTableConverter.ConvertCSVtoDataTable(new MemoryStream(Encoding.UTF8.GetBytes("a,,b\r\n1,2,3\r\n")), ','));
            Assert.Contains("empty header", empty.Message, StringComparison.OrdinalIgnoreCase);
        }

        [Fact]
        public void ConvertDataTableToList_MapsTypedValues_InvariantCulture()
        {
            DataTable table = new DataTable();
            table.Columns.Add("Name");
            table.Columns.Add("Amount");
            table.Columns.Add("When");
            table.Rows.Add("x", "1.5", "2026-01-02");
            List<Row> rows = DataTableConverter.ConvertDataTableToList<Row>(table);
            Assert.Single(rows);
            Assert.Equal("x", rows[0].Name);
            Assert.Equal(1.5m, rows[0].Amount);
            Assert.Equal(new DateTime(2026, 1, 2, 0, 0, 0, DateTimeKind.Unspecified), rows[0].When);
        }

        [Fact]
        public void ConvertDataTableToList_UnconvertibleValue_LogsWarningAndUsesDefault()
        {
            List<LogMessage> warnings = new List<LogMessage>();
            LogMessage.LogAddedEventHandler handler = (sender, e) =>
            {
                if (e.Log.Message != null && e.Log.Message.Contains("Row.Amount", StringComparison.Ordinal))
                {
                    lock (warnings)
                    {
                        warnings.Add(e.Log);
                    }
                }
            };
            LogMessage.LogAdded += handler;
            try
            {
                DataTable table = new DataTable();
                table.Columns.Add("Name");
                table.Columns.Add("Amount");
                table.Rows.Add("kept", "not a number");

                List<Row> rows = DataTableConverter.ConvertDataTableToList<Row>(table);

                Assert.Single(rows);
                Assert.Equal("kept", rows[0].Name);
                Assert.Equal(0m, rows[0].Amount);
                LogMessage warning = Assert.Single(warnings);
                Assert.Equal(MessageType.Warning, warning.messageType);
                Assert.Equal(typeof(FormatException).FullName, warning.ExceptionType);
            }
            finally
            {
                LogMessage.LogAdded -= handler;
            }
        }

        [Fact]
        public void CreateCsvFromDataTableNoHeaders_WritesRowsOnly()
        {
            string dir = Path.Combine(Path.GetTempPath(), "etl-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(dir);
            string path = Path.Combine(dir, "nohdr.csv");
            try
            {
                DataTable table = new DataTable();
                table.Columns.Add("a");
                table.Columns.Add("b");
                table.Rows.Add("1", "2");
                DataTableConverter.CreateCsvFromDataTableNoHeaders(table, path, ',');
                Assert.Equal("1,2\r\n", File.ReadAllText(path));
            }
            finally
            {
                if (Directory.Exists(dir))
                {
                    Directory.Delete(dir, true);
                }
            }
        }

        internal sealed class Row
        {
            public string? Name { get; set; }
            public decimal Amount { get; set; }
            public DateTime When { get; set; }
        }
    }
}
