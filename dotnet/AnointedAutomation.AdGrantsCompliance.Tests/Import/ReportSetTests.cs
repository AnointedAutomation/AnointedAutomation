// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using AnointedAutomation.AdGrantsCompliance.Import;
using Xunit;

namespace AnointedAutomation.AdGrantsCompliance.Tests
{
    public sealed class ReportSetTests
    {
        /// <summary>Proves two files of one report kind are refused, because they would be ambiguous.</summary>
        [Fact]
        public void Add_SameTypeTwice_Throws()
        {
            ReportSet reports = new ReportSet();
            reports.Add(ReportType.Campaign, "Campaign,Campaign status,Campaign type\n");

            ArgumentException error = Assert.Throws<ArgumentException>(
                () => reports.Add(ReportType.Campaign, "Campaign,Campaign status,Campaign type\n"));

            Assert.Contains("Campaign", error.Message, StringComparison.Ordinal);
        }
    }
}
