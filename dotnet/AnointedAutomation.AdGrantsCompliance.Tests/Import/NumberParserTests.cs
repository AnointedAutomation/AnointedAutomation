// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using AnointedAutomation.AdGrantsCompliance.Import;
using Xunit;

namespace AnointedAutomation.AdGrantsCompliance.Tests
{
    public sealed class NumberParserTests
    {
        /// <summary>Proves <c>--</c> means the export has no data, so the value is null and never zero.</summary>
        [Fact]
        public void ParseDecimal_DoubleDash_IsNull()
        {
            decimal? value = NumberParser.ParseDecimal("--", ReportType.MonthlyAccountStats, "Impr.", 2);

            Assert.Null(value);
        }

        /// <summary>Proves a trailing percent sign divides the value by 100.</summary>
        [Fact]
        public void ParseDecimal_Percent_DividesBy100()
        {
            decimal? value = NumberParser.ParseDecimal("12.5%", ReportType.Keyword, "Ctr", 2);

            Assert.Equal(0.125m, value);
        }

        /// <summary>Proves a thousands comma is a separator, so the count is 1234.</summary>
        [Fact]
        public void ParseCount_ThousandsSeparator()
        {
            long? value = NumberParser.ParseCount("1,234", ReportType.Keyword, "Impr.", 2);

            Assert.Equal(1234L, value);
        }

        /// <summary>Proves a fractional value in a count column is refused instead of rounded.</summary>
        [Fact]
        public void ParseCount_Fraction_Throws()
        {
            AdGrantsCsvException error = Assert.Throws<AdGrantsCsvException>(
                () => NumberParser.ParseCount("1.5", ReportType.Keyword, "Impr.", 2));

            Assert.Equal("Impr.", error.Column);
            Assert.Equal(2, error.Row);
        }
    }
}
