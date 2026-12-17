// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.IO;
using AnointedAutomation.AdGrantsCompliance;
using AnointedAutomation.AdGrantsCompliance.Import;
using Xunit;

namespace AnointedAutomation.AdGrantsCompliance.Tests
{
    /// <summary>
    /// Runs the whole rule set over the invented accounts under <c>Fixtures/Accounts</c>: one compliant account, one
    /// account per rule id where only that rule fails, one boundary account per rule id, and one messy account where
    /// several rules fail at once. Every fixture is invented data, and each scenario sets <c>AccountCreated</c> and a
    /// fixed clock, so a run never depends on today.
    /// </summary>
    public class FixtureAccountTests
    {
        /// <summary>
        /// Proves that an account that follows every rule gets no warning and no error, so the fixtures do not report a
        /// false positive.
        /// </summary>
        [Fact]
        public void Compliant_NoWarningsOrErrors()
        {
            ComplianceReport report = Run("compliant");

            Assert.True(report.Passed);
            Assert.Equal(0, report.warningCount);
            Assert.Equal(0, report.errorCount);
        }

        /// <summary>
        /// Proves the boundary case of each rule: a fixture that sits on the line passes, or reports the one severity the
        /// rule gives at that line (a paused ad group does not count, only excluded locations do not count, a monthly
        /// conversion action that is not counted does not count), so the boundary is tested and not only the plain
        /// failure.
        /// </summary>
        /// <param name="ruleId">The rule id the fixture sits on the boundary of.</param>
        /// <param name="scenario">The fixture folder.</param>
        /// <param name="expectedSeverity">
        /// The severity every warning or error of the fixture has, or <see cref="AdGrantSeverity.None"/> when the fixture
        /// passes.
        /// </param>
        [Theory]
        [InlineData("ctr.monthly-below-5", "edge-account-ctr", AdGrantSeverity.None)]
        [InlineData("quality-score", "edge-quality-score", AdGrantSeverity.None)]
        [InlineData("single-word-keyword", "edge-single-word-keyword", AdGrantSeverity.None)]
        [InlineData("geo.missing", "edge-geo-targeting", AdGrantSeverity.Error)]
        [InlineData("geo.missing", "edge-geo.missing", AdGrantSeverity.None)]
        [InlineData("geo.broader-than-service-area", "edge-geo.broader-than-service-area", AdGrantSeverity.None)]
        [InlineData("structure.ad-groups-per-campaign", "edge-structure-ad-groups-per-campaign", AdGrantSeverity.Error)]
        [InlineData("structure.ads-per-ad-group", "edge-structure-ads-per-ad-group", AdGrantSeverity.None)]
        [InlineData("sitelinks", "edge-sitelinks", AdGrantSeverity.None)]
        [InlineData("sitelinks.minimum", "edge-sitelinks.minimum", AdGrantSeverity.Error)]
        [InlineData("conversion.none", "edge-conversion-none", AdGrantSeverity.Error)]
        [InlineData("conversion.zero-month", "edge-conversion-zero-month", AdGrantSeverity.Warning)]
        [InlineData("conversion.non-qualifying", "edge-conversion-non-qualifying", AdGrantSeverity.None)]
        public void Edge_ExpectedOutcome(string ruleId, string scenario, AdGrantSeverity expectedSeverity)
        {
            ComplianceReport report = Run(scenario);
            List<AdGrantsFinding> failing = Failing(report);

            if (expectedSeverity == AdGrantSeverity.None)
            {
                Assert.Empty(failing);
                return;
            }

            Assert.NotEmpty(failing);
            string[] expected = ruleId.Split('|');
            for (int i = 0; i < failing.Count; i++)
            {
                Assert.Contains(failing[i].RuleId, expected);
                Assert.Equal(expectedSeverity, failing[i].severity);
            }
        }

        /// <summary>
        /// Proves that each single-violation account fails with exactly the warning or error the folder names, so a
        /// fixture cannot hide a second problem. When a legacy rule and a new rule cover the same condition, the
        /// expected ids are joined by <c>|</c> and the fixture must report exactly that set.
        /// </summary>
        /// <param name="scenario">The fixture folder.</param>
        /// <param name="ruleId">The rule id the folder violates, or the ids joined by <c>|</c>.</param>
        [Theory]
        [InlineData("fail-account-ctr", "ctr.monthly-below-5")]
        [InlineData("fail-quality-score", "quality-score")]
        [InlineData("fail-single-word-keyword", "single-word-keyword")]
        [InlineData("fail-geo-targeting", "geo.missing")]
        [InlineData("fail-geo.missing", "geo.missing|geo.broader-than-service-area")]
        [InlineData("fail-geo.broader-than-service-area", "geo.broader-than-service-area")]
        [InlineData("fail-structure-ad-groups-per-campaign", "structure.ad-groups-per-campaign")]
        [InlineData("fail-structure-ads-per-ad-group", "structure.ads-per-ad-group")]
        [InlineData("fail-sitelinks", "sitelinks.minimum")]
        [InlineData("fail-sitelinks.minimum", "sitelinks.minimum")]
        [InlineData("fail-conversion-none", "conversion.none")]
        [InlineData("fail-conversion-zero-month", "conversion.zero-month")]
        [InlineData("fail-conversion-non-qualifying", "conversion.non-qualifying")]
        public void Fail_OnlyThatRuleFails(string scenario, string ruleId)
        {
            ComplianceReport report = Run(scenario);
            List<AdGrantsFinding> failing = Failing(report);
            List<string> found = new List<string>();
            for (int i = 0; i < failing.Count; i++)
            {
                if (!found.Contains(failing[i].RuleId))
                {
                    found.Add(failing[i].RuleId);
                }
            }

            found.Sort(StringComparer.Ordinal);
            string[] expected = ruleId.Split('|');
            Array.Sort(expected, StringComparer.Ordinal);
            Assert.Equal(string.Join(",", expected), string.Join(",", found));
        }

        /// <summary>
        /// Proves that one account can break several rules at once and that the failing rule ids are exactly the ones the
        /// fixture was built to break, so a reader sees each problem once.
        /// </summary>
        [Fact]
        public void MessyMixed_ExpectedRuleIds()
        {
            string[] expected = new string[]
            {
                "ctr.monthly-below-5",
                "ctr.two-consecutive-months",
                "quality-score",
                "single-word-keyword",
                "sitelinks.minimum",
                "structure.ads-per-ad-group",
            };

            ComplianceReport report = Run("messy-mixed");
            List<string> found = new List<string>();
            List<AdGrantsFinding> failing = Failing(report);
            for (int i = 0; i < failing.Count; i++)
            {
                if (!found.Contains(failing[i].RuleId))
                {
                    found.Add(failing[i].RuleId);
                }
            }

            found.Sort(StringComparer.Ordinal);
            Assert.Equal(string.Join(",", expected), string.Join(",", found));
        }

        /// <summary>Adds one CSV file of a fixture folder to the report set.</summary>
        /// <param name="reports">The report set.</param>
        /// <param name="report">The report type.</param>
        /// <param name="folder">The fixture folder.</param>
        /// <param name="fileName">The file name.</param>
        private static void Add(ReportSet reports, ReportType report, string folder, string fileName)
        {
            reports.Add(report, File.ReadAllText(Path.Combine(folder, fileName)));
        }

        /// <summary>Collects the findings a person must act on: warnings and errors.</summary>
        /// <param name="report">The report.</param>
        /// <returns>The findings with a warning or an error.</returns>
        private static List<AdGrantsFinding> Failing(ComplianceReport report)
        {
            List<AdGrantsFinding> failing = new List<AdGrantsFinding>();
            for (int i = 0; i < report.Findings.Count; i++)
            {
                AdGrantsFinding finding = report.Findings[i];
                if (finding.severity == AdGrantSeverity.Warning || finding.severity == AdGrantSeverity.Error)
                {
                    failing.Add(finding);
                }
            }

            return failing;
        }

        /// <summary>Builds the snapshot of one fixture folder.</summary>
        /// <param name="scenario">The fixture folder name.</param>
        /// <returns>The snapshot.</returns>
        private static AccountSnapshot Load(string scenario)
        {
            string folder = Path.Combine(AppContext.BaseDirectory, "Fixtures", "Accounts", scenario);
            ReportSet reports = new ReportSet();
            Add(reports, ReportType.Campaign, folder, "campaigns.csv");
            Add(reports, ReportType.AdGroup, folder, "ad-groups.csv");
            Add(reports, ReportType.Ad, folder, "ads.csv");
            Add(reports, ReportType.Keyword, folder, "keywords.csv");
            Add(reports, ReportType.Location, folder, "locations.csv");
            Add(reports, ReportType.SitelinkAsset, folder, "sitelinks.csv");
            Add(reports, ReportType.Conversion, folder, "conversions.csv");
            Add(reports, ReportType.MonthlyAccountStats, folder, "performance.csv");
            return SnapshotBuilder.FromReports(reports);
        }

        /// <summary>Runs every rule over one fixture account.</summary>
        /// <param name="scenario">The fixture folder name.</param>
        /// <returns>The report.</returns>
        private static ComplianceReport Run(string scenario)
        {
            ComplianceOptions options = new ComplianceOptions
            {
                accountCreated = new DateOnly(2020, 1, 1),
                clock = new FixedClock(2026, 12, 10),
                ServiceAreaLocations = new List<string> { "Denver" }.AsReadOnly(),
            };

            return new ComplianceLinter(options).Run(Load(scenario));
        }
    }
}
