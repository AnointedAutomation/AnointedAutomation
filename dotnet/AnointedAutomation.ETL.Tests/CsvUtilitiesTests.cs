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
    public class CsvRecordWriterTests
    {
        [Fact]
        public void Write_RoundTripsExactHeadersAndRows()
        {
            List<CsvRecord> records = new List<CsvRecord>
            {
                new CsvRecord(1, 1, new[] { "name", "note", "amount" }),
                new CsvRecord(2, 2, new[] { "a,b", "line1\r\nline2", "he said \"hi\"" }),
                new CsvRecord(3, 3, new[] { "", "LF\ninside", "00123" }),
            };
            StringWriter writer = new StringWriter();
            CsvRecordWriter.Write(writer, records, new CsvOptions());

            string text = writer.ToString();
            Assert.Equal("name,note,amount\r\n\"a,b\",\"line1\r\nline2\",\"he said \"\"hi\"\"\"\r\n,\"LF\ninside\",00123\r\n", text);

            IReadOnlyList<CsvRecord> readBack = CsvRecordReader.ReadAll(new StringReader(text), new CsvOptions());
            Assert.Equal(3, readBack.Count);
            Assert.Equal(records[0].Cells, readBack[0].Cells);
            Assert.Equal(records[1].Cells, readBack[1].Cells);
            Assert.Equal(records[2].Cells, readBack[2].Cells);
        }

        [Fact]
        public void PublishNewFile_WritesCompleteFile()
        {
            string dir = Path.Combine(Path.GetTempPath(), "etl-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(dir);
            string path = Path.Combine(dir, "out.csv");
            try
            {
                CsvRecordWriter.PublishNewFile(path, new[]
                {
                    new CsvRecord(1, 1, new[] { "a", "b" }),
                    new CsvRecord(2, 2, new[] { "1", "2" }),
                });
                string text = File.ReadAllText(path);
                Assert.Equal("a,b\r\n1,2\r\n", text);
                Assert.False(Directory.GetFiles(dir, ".etl-tmp-*.csv").Any());
            }
            finally
            {
                if (Directory.Exists(dir))
                {
                    Directory.Delete(dir, true);
                }
            }
        }
    }

    public class CsvRecordReaderMoreTests
    {
        [Fact]
        public void Read_SkipsUtf8Bom()
        {
            string text = "\uFEFFname,value\r\nx,1\r\n";
            IReadOnlyList<CsvRecord> records = CsvRecordReader.ReadAll(new StringReader(text), new CsvOptions());
            Assert.Equal("name", records[0].Cells[0]);
            Assert.Equal("x", records[1].Cells[0]);
        }

        [Fact]
        public void Read_TrimValues_Option()
        {
            IReadOnlyList<CsvRecord> records = CsvRecordReader.ReadAll(new StringReader(" a , b \r\n 1 , 2 \r\n"), new CsvOptions { TrimValues = true });
            Assert.Equal(new[] { "a", "b" }, records[0].Cells.ToArray());
            Assert.Equal(new[] { "1", "2" }, records[1].Cells.ToArray());
        }

        [Fact]
        public void Read_StrictRowWidthFalse_AllowsRagged()
        {
            IReadOnlyList<CsvRecord> records = CsvRecordReader.ReadAll(new StringReader("a,b\r\n1\r\n"), new CsvOptions { StrictRowWidth = false, ExpectedCellCount = 2 });
            Assert.Single(records[1].Cells);
        }

        [Fact]
        public async Task ReadAsync_CanBeCancelledMidway()
        {
            using CancellationTokenSource cts = new CancellationTokenSource();
            int count = 0;
            await Assert.ThrowsAnyAsync<OperationCanceledException>(async () =>
            {
                await foreach (CsvRecord record in CsvRecordReader.ReadAsync(new SlowReader("a,b\r\n1,2\r\n3,4\r\n"), cts.Token))
                {
                    count++;
                    if (count == 1)
                    {
                        await cts.CancelAsync();
                    }
                }
            });
            Assert.Equal(1, count);
        }

        private sealed class SlowReader : TextReader
        {
            private readonly string _text;
            private int _index;

            public SlowReader(string text)
            {
                _text = text;
            }

            public override int Read(char[] buffer, int index, int count)
            {
                if (_index >= _text.Length)
                {
                    return 0;
                }
                buffer[index] = _text[_index];
                _index++;
                return 1;
            }

            public override async Task<int> ReadAsync(char[] buffer, int index, int count)
            {
                await Task.Yield();
                return Read(buffer, index, count);
            }

            public override ValueTask<int> ReadAsync(Memory<char> buffer, CancellationToken cancellationToken = default)
            {
                cancellationToken.ThrowIfCancellationRequested();
                if (_index >= _text.Length)
                {
                    return new ValueTask<int>(0);
                }
                buffer.Span[0] = _text[_index];
                _index++;
                return new ValueTask<int>(1);
            }
        }

        [Fact]
        public void Read_LargePayload_30kRows()
        {
            StringBuilder sb = new StringBuilder();
            sb.Append("id,value\r\n");
            for (int i = 0; i < 30000; i++)
            {
                sb.Append(i.ToString(CultureInfo.InvariantCulture));
                sb.Append(",v");
                sb.Append(i.ToString(CultureInfo.InvariantCulture));
                sb.Append("\r\n");
            }
            IReadOnlyList<CsvRecord> records = CsvRecordReader.ReadAll(new StringReader(sb.ToString()), new CsvOptions());
            Assert.Equal(30001, records.Count);
            Assert.Equal("29999", records[30000].Cells[0]);
        }
    }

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

    public class DataReaderConverterTests
    {
        [Fact]
        public void CreateCsvFromDataReader_RoundTrips()
        {
            DataTable table = new DataTable();
            table.Columns.Add("id");
            table.Columns.Add("note");
            table.Rows.Add("1", "hello,world");
            table.Rows.Add("2", "line1\nline2");

            string dir = Path.Combine(Path.GetTempPath(), "etl-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(dir);
            string path = Path.Combine(dir, "reader.csv");
            try
            {
                using IDataReader reader = table.CreateDataReader();
                DataReaderConverter.CreateCsvFromDataReader(reader, path, ',');
                DataTable roundTrip = DataTableConverter.ConvertCSVtoDataTable(path, ',');
                Assert.Equal(2, roundTrip.Rows.Count);
                Assert.Equal("hello,world", roundTrip.Rows[0]["note"]);
                Assert.Equal("line1\nline2", roundTrip.Rows[1]["note"]);
            }
            finally
            {
                if (Directory.Exists(dir))
                {
                    Directory.Delete(dir, true);
                }
            }
        }
    }
}
