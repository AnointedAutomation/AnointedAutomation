// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.IO;
using AnointedAutomation.AdGrantsCompliance.Import;
using Xunit;

namespace AnointedAutomation.AdGrantsCompliance.Tests
{
    public sealed class CsvReaderTests
    {
        /// <summary>Proves a quoted field holds its comma and its newline as one cell, not two cells or two rows.</summary>
        [Fact]
        public void Parse_QuotedCommaAndNewline_OneCell()
        {
            IReadOnlyList<AnointedAutomation.AdGrantsCompliance.Import.CsvRow> rows =
                CsvReader.Parse(new StringReader("\"a,b\nc\""));

            Assert.Single(rows);
            Assert.Single(rows[0].Cells);
            Assert.Equal("a,b\nc", rows[0].Cells[0]);
        }

        /// <summary>Proves a doubled quote inside a quoted field becomes one quote.</summary>
        [Fact]
        public void Parse_DoubledQuote_Unescaped()
        {
            IReadOnlyList<AnointedAutomation.AdGrantsCompliance.Import.CsvRow> rows =
                CsvReader.Parse(new StringReader("\"say \"\"hi\"\"\""));

            Assert.Single(rows);
            Assert.Equal("say \"hi\"", rows[0].Cells[0]);
        }

        /// <summary>Proves a UTF-8 byte order mark is not left on the first cell, so the first header matches.</summary>
        [Fact]
        public void Parse_Bom_Stripped()
        {
            IReadOnlyList<AnointedAutomation.AdGrantsCompliance.Import.CsvRow> rows =
                CsvReader.Parse(new StringReader("\uFEFFCampaign,Campaign status\n"));

            Assert.Equal("Campaign", rows[0].Cells[0]);
        }

        /// <summary>Proves a quote that is never closed is refused with its starting line, not read as data.</summary>
        [Fact]
        public void Parse_UnterminatedQuote_Throws()
        {
            AdGrantsCsvException error = Assert.Throws<AdGrantsCsvException>(
                () => CsvReader.Parse(new StringReader("\"a,b\nc")));

            Assert.Equal(string.Empty, error.Column);
            Assert.Equal(1, error.Row);
        }
    }
}
