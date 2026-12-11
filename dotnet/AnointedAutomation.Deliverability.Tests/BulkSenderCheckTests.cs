// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using AnointedAutomation.Deliverability.Checks;
using Xunit;

namespace AnointedAutomation.Deliverability.Tests
{
    /// <summary>Covers #842: the bulk-sender score over the four checks and the measured sending profile.</summary>
    public class BulkSenderCheckTests
    {
        /// <summary>Proves a clean set of checks with a good profile scores 100.</summary>
        [Fact]
        public void Check_AllPass_ScoreIs100()
        {
            BulkSenderResult result = BulkSenderCheck.Check(
                Report(), Report(), Report(), Report(),
                new BulkSenderProfile(0.05, true, true));

            Assert.Equal(100, result.Score);
            Assert.True(result.Report.Passed);
            Assert.Contains(result.Report.Findings, finding => string.Equals(finding.Code, "readiness.score", System.StringComparison.Ordinal));
        }

        /// <summary>Proves each failing authentication check costs 20 points and names its own code.</summary>
        [Fact]
        public void Check_ThreeFailingAreas_ScoreIs40()
        {
            DeliverabilityReport failed = ErrorReport();

            BulkSenderResult result = BulkSenderCheck.Check(
                failed, failed, failed, Report(),
                new BulkSenderProfile(0.05, true, true));

            Assert.Equal(40, result.Score);
            Assert.Contains(result.Report.Findings, finding => string.Equals(finding.Code, "readiness.spf.failed", System.StringComparison.Ordinal));
            Assert.Contains(result.Report.Findings, finding => string.Equals(finding.Code, "readiness.dkim.failed", System.StringComparison.Ordinal));
            Assert.Contains(result.Report.Findings, finding => string.Equals(finding.Code, "readiness.dmarc.failed", System.StringComparison.Ordinal));
            Assert.False(result.Report.Passed);
        }

        /// <summary>Proves a spam rate at 0.30 percent is an error, the Gmail and Yahoo threshold.</summary>
        [Fact]
        public void Check_SpamRateAtThreshold_IsError()
        {
            BulkSenderResult result = BulkSenderCheck.Check(
                Report(), Report(), Report(), Report(),
                new BulkSenderProfile(0.30, true, true));

            DeliverabilityFinding finding = Assert.Single(result.Report.Findings, item => string.Equals(item.Code, "readiness.spam-rate.high", System.StringComparison.Ordinal));
            Assert.Equal("0.30 percent", finding.Evidence);
            Assert.Equal(80, result.Score);
        }

        /// <summary>Proves a spam rate from 0.10 to 0.29 percent is a warning, not an error.</summary>
        [Fact]
        public void Check_SpamRateElevated_IsWarning()
        {
            BulkSenderResult result = BulkSenderCheck.Check(
                Report(), Report(), Report(), Report(),
                new BulkSenderProfile(0.12, true, true));

            Assert.True(result.Report.Passed);
            Assert.Contains(result.Report.Findings, finding => string.Equals(finding.Code, "readiness.spam-rate.elevated", System.StringComparison.Ordinal));
            Assert.Equal(95, result.Score);
        }

        /// <summary>Proves a missing reverse DNS and TLS each cost 5 points and warn.</summary>
        [Fact]
        public void Check_NoReverseDnsOrTls_ScoreIs90()
        {
            BulkSenderResult result = BulkSenderCheck.Check(
                Report(), Report(), Report(), Report(),
                new BulkSenderProfile(0.05, false, false));

            Assert.Equal(90, result.Score);
            Assert.Contains(result.Report.Findings, finding => string.Equals(finding.Code, "readiness.reverse-dns.missing", System.StringComparison.Ordinal));
            Assert.Contains(result.Report.Findings, finding => string.Equals(finding.Code, "readiness.tls.missing", System.StringComparison.Ordinal));
        }

        /// <summary>Proves an audit without a profile skips those checks with an info finding, never assuming a value.</summary>
        [Fact]
        public void Check_NoProfile_SkipsWithInfo()
        {
            BulkSenderResult result = BulkSenderCheck.Check(Report(), Report(), Report(), Report(), null);

            Assert.Equal(100, result.Score);
            DeliverabilityFinding finding = Assert.Single(result.Report.Findings, item => string.Equals(item.Code, "readiness.profile.skipped", System.StringComparison.Ordinal));
            Assert.Equal(DeliverabilitySeverity.Info, finding.Severity);
        }

        /// <summary>Proves a spam rate outside 0-100 is rejected instead of being clamped.</summary>
        [Fact]
        public void Profile_SpamRateAbove100_Throws()
        {
            Assert.Throws<System.ArgumentException>(() => new BulkSenderProfile(101, true, true));
        }

        private static DeliverabilityReport Report()
        {
            return new DeliverabilityReport();
        }

        private static DeliverabilityReport ErrorReport()
        {
            DeliverabilityReport report = new DeliverabilityReport();
            report.Add(new DeliverabilityFinding("test.error", DeliverabilitySeverity.Error, "An error.", "evidence", "https://www.rfc-editor.org/rfc/rfc7208"));
            return report;
        }
    }
}
