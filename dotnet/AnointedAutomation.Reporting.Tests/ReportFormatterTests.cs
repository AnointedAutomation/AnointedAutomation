// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Globalization;
using AnointedAutomation.Reporting;
using Xunit;

namespace AnointedAutomation.Reporting.Tests
{
    /// <summary>
    /// Tests for <see cref="ReportFormatter"/> cell formatting.
    /// </summary>
    public class ReportFormatterTests
    {
        /// <summary>
        /// A null culture throws.
        /// </summary>
        [Fact]
        public void Formatter_NullCulture_Throws()
        {
            Assert.Throws<ArgumentNullException>(() => new ReportFormatter(null!, null));
        }

        /// <summary>
        /// A blank header throws.
        /// </summary>
        [Fact]
        public void Format_BlankHeader_Throws()
        {
            ReportFormatter formatter = new ReportFormatter(CultureInfo.InvariantCulture, null);

            Assert.Throws<ArgumentException>(() => formatter.Format(1m, " "));
        }

        /// <summary>
        /// A per-header custom format string is applied to the cell value.
        /// </summary>
        [Fact]
        public void Format_CustomFormat_Applied()
        {
            Dictionary<string, string> formats = new Dictionary<string, string>
            {
                ["Amount"] = "F2",
            };
            ReportFormatter formatter = new ReportFormatter(CultureInfo.InvariantCulture, formats);

            Assert.Equal("5.00", formatter.Format(5m, "Amount"));
        }

        /// <summary>
        /// A decimal value formatted with German culture uses a comma decimal separator while the underlying
        /// value is unchanged.
        /// </summary>
        [Fact]
        public void Format_GermanCulture_CommaDecimalValueUnchanged()
        {
            Dictionary<string, string> formats = new Dictionary<string, string>();
            ReportFormatter formatter = new ReportFormatter(new CultureInfo("de-DE"), formats);

            string text = formatter.Format(1234.56m, "Amount");

            Assert.Equal("1234,56", text);
        }

        /// <summary>
        /// A null cell renders as an empty string.
        /// </summary>
        [Fact]
        public void Format_Null_RendersEmptyString()
        {
            ReportFormatter formatter = new ReportFormatter(CultureInfo.InvariantCulture, null);

            Assert.Equal(string.Empty, formatter.Format(null, "Amount"));
        }

    }
}
