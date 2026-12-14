// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using AnointedAutomation.DonationReceipts.Formatting;
using Xunit;

namespace AnointedAutomation.DonationReceipts.Tests
{
    /// <summary>Covers #827: money is formatted from integer minor units, the same way on every machine.</summary>
    public class MoneyFormatTests
    {
        /// <summary>Proves the dollars, cents and grouping commas of a US dollar amount.</summary>
        /// <param name="minor">The amount in integer minor units.</param>
        /// <param name="expected">The exact formatted text.</param>
        [Theory]
        [InlineData(0L, "$0.00")]
        [InlineData(5L, "$0.05")]
        [InlineData(25000L, "$250.00")]
        [InlineData(123456L, "$1,234.56")]
        [InlineData(100000000L, "$1,000,000.00")]
        [InlineData(-123L, "-$1.23")]
        public void Usd_Formats(long minor, string expected)
        {
            Assert.Equal(expected, MoneyFormat.Usd(minor));
        }
    }
}
