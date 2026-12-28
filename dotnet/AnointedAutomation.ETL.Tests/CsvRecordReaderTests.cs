// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System.Collections.Generic;
using System.IO;
using System.Linq;
using AnointedAutomation.ETL;
using Xunit;

namespace AnointedAutomation.ETL.Tests
{
    /// <summary>Tests for the streaming CSV record reader.</summary>
    public sealed class CsvRecordReaderTests
    {
        /// <summary>Proves CRLF record separators, doubled quotes inside quoted fields, and a quoted embedded newline all parse into the exact cells.</summary>
        [Fact]
        public void Read_PreservesCrlfRecordsAndDoubledQuotes()
        {
            const string csv = "Id,Name,Note\r\n1,Ann,\"hello, world\"\r\n2,Bob,\"say \"\"hi\"\"\"\r\n3,Carol,\"line1\nline2\"\r\n";

            List<CsvRecord> records = CsvRecordReader.ReadAll(new StringReader(csv), new CsvOptions()).ToList();

            Assert.Equal(4, records.Count);
            Assert.Equal(new[] { "Id", "Name", "Note" }, records[0].Cells);
            Assert.Equal(new[] { "2", "Bob", "say \"hi\"" }, records[2].Cells);
            Assert.Equal(new[] { "3", "Carol", "line1\nline2" }, records[3].Cells);
        }

        /// <summary>Proves an LF-only file without a trailing newline still reads its final record.</summary>
        [Fact]
        public void Read_ParsesLfOnlyFileWithoutTrailingNewline()
        {
            const string csv = "Id,Name\n1,Ann\n2,Bob";

            List<CsvRecord> records = CsvRecordReader.ReadAll(new StringReader(csv), new CsvOptions()).ToList();

            Assert.Equal(3, records.Count);
            Assert.Equal("Bob", records[2].Cells[1]);
        }

        /// <summary>Proves a row with too few cells is rejected with its logical row and starting physical line instead of failing later with an index error.</summary>
        [Fact]
        public void Read_RejectsShortRowWithRowAndLine()
        {
            const string csv = "Id,Name\n1,Ann\n2\n";

            CsvException exception = Assert.Throws<CsvException>(() => CsvRecordReader.ReadAll(new StringReader(csv), new CsvOptions { ExpectedCellCount = 2 }).ToList());

            Assert.Equal(3, exception.LogicalRow);
            Assert.Equal(3, exception.PhysicalLine);
        }
    }
}