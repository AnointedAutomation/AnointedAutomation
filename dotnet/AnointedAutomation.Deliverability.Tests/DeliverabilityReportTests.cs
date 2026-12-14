// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using Xunit;

namespace AnointedAutomation.Deliverability.Tests
{
    /// <summary>Covers #836: the report every check returns, its deterministic order and its JSON shape.</summary>
    public class DeliverabilityReportTests
    {
        /// <summary>Proves findings come back sorted by severity descending, then code ordinal, then evidence.</summary>
        [Fact]
        public void Findings_AreSortedBySeverityThenCode()
        {
            DeliverabilityReport report = new DeliverabilityReport();
            report.Add(NewFinding("b.x", DeliverabilitySeverity.Info, "info"));
            report.Add(NewFinding("a.y", DeliverabilitySeverity.Error, "error"));
            report.Add(NewFinding("a.a", DeliverabilitySeverity.Error, "error"));

            IReadOnlyList<DeliverabilityFinding> findings = report.Findings;

            Assert.Equal("a.a", findings[0].Code);
            Assert.Equal("a.y", findings[1].Code);
            Assert.Equal("b.x", findings[2].Code);
        }

        /// <summary>Proves findings with the same severity and code are ordered by evidence, so output is stable.</summary>
        [Fact]
        public void Findings_AreSortedByEvidenceWithinTheSameCode()
        {
            DeliverabilityReport report = new DeliverabilityReport();
            report.Add(NewFinding("dns.multiple-txt", DeliverabilitySeverity.Warning, "b record"));
            report.Add(NewFinding("dns.multiple-txt", DeliverabilitySeverity.Warning, "a record"));

            IReadOnlyList<DeliverabilityFinding> findings = report.Findings;

            Assert.Equal("a record", findings[0].Evidence);
            Assert.Equal("b record", findings[1].Evidence);
        }

        /// <summary>Proves a report only passes while it holds no error, and counts each severity.</summary>
        [Fact]
        public void Passed_FalseWhenAnyError()
        {
            DeliverabilityReport report = new DeliverabilityReport();
            Assert.True(report.Passed);
            Assert.Equal(0, report.ErrorCount);
            Assert.Equal(0, report.WarningCount);
            Assert.Equal(0, report.InfoCount);

            report.Add(NewFinding("dmarc.record.missing", DeliverabilitySeverity.Warning, "warning"));
            Assert.True(report.Passed);
            Assert.Equal(1, report.WarningCount);

            report.Add(NewFinding("spf.record.missing", DeliverabilitySeverity.Error, "error"));
            Assert.False(report.Passed);
            Assert.Equal(1, report.ErrorCount);

            report.Add(NewFinding("dmarc.rua.missing", DeliverabilitySeverity.Info, "info"));
            Assert.Equal(1, report.InfoCount);
        }

        /// <summary>Proves every finding of another sequence is added, and a null one is rejected rather than skipped.</summary>
        [Fact]
        public void AddRange_AddsEveryFinding()
        {
            DeliverabilityReport report = new DeliverabilityReport();
            List<DeliverabilityFinding> findings = new List<DeliverabilityFinding>();
            findings.Add(NewFinding("a.a", DeliverabilitySeverity.Error, "error"));
            findings.Add(NewFinding("b.b", DeliverabilitySeverity.Info, "info"));

            report.AddRange(findings);

            Assert.Equal(2, report.Findings.Count);
            Assert.Throws<ArgumentNullException>(() => report.AddRange(null!));
            Assert.Throws<ArgumentNullException>(() => report.Add(null!));
        }

        /// <summary>Proves the JSON is exactly the shape the npm package returns from <c>toJSON()</c>.</summary>
        [Fact]
        public void ToJson_ShapeMatches()
        {
            DeliverabilityReport report = new DeliverabilityReport();
            report.Add(new DeliverabilityFinding(
                "spf.record.missing",
                DeliverabilitySeverity.Error,
                "The domain has no SPF record.",
                "no TXT record at example.com",
                "https://www.rfc-editor.org/rfc/rfc7208#section-3.4"));

            Assert.Equal(
                "{\"passed\":false,\"errorCount\":1,\"warningCount\":0,\"infoCount\":0,\"findings\":[{\"code\":\"spf.record.missing\",\"severity\":\"error\",\"message\":\"The domain has no SPF record.\",\"evidence\":\"no TXT record at example.com\",\"docUrl\":\"https://www.rfc-editor.org/rfc/rfc7208#section-3.4\"}]}",
                report.ToJson());
        }

        /// <summary>Proves an empty report serialises with an empty findings array and passes.</summary>
        [Fact]
        public void ToJson_EmptyReport()
        {
            DeliverabilityReport report = new DeliverabilityReport();

            Assert.Equal(
                "{\"passed\":true,\"errorCount\":0,\"warningCount\":0,\"infoCount\":0,\"findings\":[]}",
                report.ToJson());
        }

        private static DeliverabilityFinding NewFinding(string code, DeliverabilitySeverity severity, string evidence)
        {
            return new DeliverabilityFinding(
                code,
                severity,
                "A message.",
                evidence,
                "https://www.rfc-editor.org/rfc/rfc7208");
        }
    }
}
