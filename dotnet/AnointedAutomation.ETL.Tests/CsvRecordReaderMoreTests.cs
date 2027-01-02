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
}
