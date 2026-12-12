// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using AnointedAutomation.AdGrantsCompliance.Reporting;
using Xunit;

namespace AnointedAutomation.AdGrantsCompliance.Tests
{
    public sealed class BaselineTests
    {
        /// <summary>Proves a baseline removes the finding it names and keeps the new one, and counts one suppression.</summary>
        [Fact]
        public void Apply_SuppressesKnown_KeepsNew()
        {
            List<AdGrantsFinding> findings = new List<AdGrantsFinding>
            {
                new AdGrantsFinding(
                    "account-ctr",
                    AdGrantSeverity.Warning,
                    "The account CTR for 2026-01 is below 5 percent.",
                    PolicySources.AccountManagement,
                    FindingConfidence.Confirmed,
                    "2026-01"),
                new AdGrantsFinding(
                    "account-ctr",
                    AdGrantSeverity.Warning,
                    "The account CTR for 2026-02 is below 5 percent.",
                    PolicySources.AccountManagement,
                    FindingConfidence.Confirmed,
                    "2026-02"),
            };
            ComplianceReport report = new ComplianceReport(findings.AsReadOnly());
            Baseline baseline = Baseline.Parse("{\n  \"fingerprints\": [\n    \"account-ctr|2026-01\"\n  ]\n}");

            int suppressed;
            ComplianceReport result = baseline.Apply(report, out suppressed);

            Assert.Equal(1, suppressed);
            AdGrantsFinding kept = Assert.Single(result.Findings);
            Assert.Equal("2026-02", kept.Subject);
        }

        /// <summary>Proves a baseline without the fingerprints array is refused, so a typo never hides a finding.</summary>
        [Fact]
        public void Parse_MissingArray_Throws()
        {
            Assert.Throws<ArgumentException>(() => Baseline.Parse("{ \"known\": [] }"));
        }
    }
}
