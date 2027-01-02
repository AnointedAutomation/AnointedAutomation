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
}
