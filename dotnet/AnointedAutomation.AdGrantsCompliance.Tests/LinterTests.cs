// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using Xunit;

namespace AnointedAutomation.AdGrantsCompliance.Tests
{
    public sealed class LinterTests
    {
        /// <summary>The rules run in the documented order, so two runs list the findings the same way.</summary>
        [Fact]
        public void Linter_Rules_AreInPolicyOrder()
        {
            ComplianceLinter linter = new ComplianceLinter(Options());
            string[] expected =
            {
                "ctr.monthly-below-5",
                "ctr.two-consecutive-months",
                "quality-score",
                "single-word-keyword",
                "geo-targeting",
                "geo.missing",
                "geo.broader-than-service-area",
                "structure.ad-groups-per-campaign",
                "structure.ads-per-ad-group",
                "sitelinks",
                "sitelinks.minimum",
                "conversion.none",
                "conversion.zero-month",
                "conversion.non-qualifying",
            };

            Assert.Equal(expected.Length, linter.Rules.Count);
            for (int i = 0; i < expected.Length; i++)
            {
                Assert.Equal(expected[i], linter.Rules[i].Id);
            }
        }

        /// <summary>Every rule cites an https policy page checked on the release date.</summary>
        [Fact]
        public void Linter_EveryRule_CitesAPolicyPageAndDate()
        {
            ComplianceLinter linter = new ComplianceLinter(Options());

            for (int i = 0; i < linter.Rules.Count; i++)
            {
                Assert.StartsWith("https://", linter.Rules[i].Source.Url, StringComparison.Ordinal);
                Assert.Equal(PolicySources.VerifiedOn, linter.Rules[i].Source.verifiedOn);
            }

            Assert.Equal(FindingConfidence.Unconfirmed, linter.Rules[2].confidence);
            Assert.Equal(FindingConfidence.Unconfirmed, linter.Rules[8].confidence);
        }

        /// <summary>
        /// A compliant account passes: its only finding is the Info skip of the breadth rule, because no service area is
        /// declared, so nothing fails the gate.
        /// </summary>
        [Fact]
        public void Linter_CompliantAccount_Passes()
        {
            AccountSnapshot snapshot = SampleAccount.Snapshot(
                SampleAccount.Campaign("Community", GeoSetting.Presence, SampleAccount.City("Denver")));

            ComplianceReport report = new ComplianceLinter(Options()).Run(snapshot);

            Assert.True(report.Passed);
            AdGrantsFinding finding = Assert.Single(report.Findings);
            Assert.Equal(AdGrantSeverity.Info, finding.severity);
            Assert.Equal("geo.broader-than-service-area", finding.RuleId);
        }

        /// <summary>A declared service area that holds a blank entry is refused before a run starts.</summary>
        [Fact]
        public void Linter_BlankServiceAreaLocation_Throws()
        {
            ComplianceOptions options = Options();
            options.ServiceAreaLocations = new List<string> { "Denver", " " }.AsReadOnly();

            Assert.Throws<ArgumentException>(() => new ComplianceLinter(options));
        }

        /// <summary>A null service area location list is refused before a run starts.</summary>
        [Fact]
        public void Linter_NullServiceAreaLocations_Throws()
        {
            ComplianceOptions options = Options();
            options.ServiceAreaLocations = null!;

            Assert.Throws<ArgumentException>(() => new ComplianceLinter(options));
        }

        /// <summary>The committed fixture account fails with five errors, two warnings and one info finding.</summary>
        [Fact]
        public void Linter_FixtureAccount_FailsWithTheExpectedCounts()
        {
            ComplianceReport report = new ComplianceLinter(Options()).Run(Fixtures.Snapshot());

            Assert.False(report.Passed);
            Assert.Equal(5, report.errorCount);
            Assert.Equal(2, report.warningCount);
            Assert.Equal(1, report.infoCount);
        }

        /// <summary>The text report is exactly the committed golden file.</summary>
        [Fact]
        public void Writer_Text_MatchesGolden()
        {
            ComplianceReport report = new ComplianceLinter(Options()).Run(Fixtures.Snapshot());
            string expected = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Fixtures", "report.txt"));

            Assert.Equal(expected, ComplianceReportWriter.ToText(report));
        }

        /// <summary>The text report uses LF endings and ends with one newline, so it is byte identical on every run.</summary>
        [Fact]
        public void Writer_Text_TwoRuns_AreIdentical()
        {
            ComplianceReport report = new ComplianceLinter(Options()).Run(Fixtures.Snapshot());
            string first = ComplianceReportWriter.ToText(report);
            string second = ComplianceReportWriter.ToText(report);

            Assert.Equal(first, second);
            Assert.DoesNotContain("\r", first, StringComparison.Ordinal);
            Assert.EndsWith("\n", first, StringComparison.Ordinal);
        }

        /// <summary>An unconfirmed rule is marked in the text, so a reader knows the policy wording is not settled.</summary>
        [Fact]
        public void Writer_Text_MarksTheUnconfirmedRules()
        {
            ComplianceReport report = new ComplianceLinter(Options()).Run(Fixtures.Snapshot());
            string text = ComplianceReportWriter.ToText(report);

            Assert.Contains("[unconfirmed wording]", text, StringComparison.Ordinal);
            Assert.Contains("verified 2026-12-09", text, StringComparison.Ordinal);
        }

        /// <summary>The JSON parses, holds the counts, and repeats the policy URL and date on every finding.</summary>
        [Fact]
        public void Writer_Json_ParsesWithCountsAndVerifiedDate()
        {
            ComplianceReport report = new ComplianceLinter(Options()).Run(Fixtures.Snapshot());
            string json = ComplianceReportWriter.ToJson(report);

            using (JsonDocument document = JsonDocument.Parse(json))
            {
                JsonElement root = document.RootElement;
                Assert.False(root.GetProperty("passed").GetBoolean());
                Assert.Equal(5, root.GetProperty("counts").GetProperty("error").GetInt32());
                JsonElement firstFinding = root.GetProperty("findings")[0];
                Assert.Equal("ctr.monthly-below-5", firstFinding.GetProperty("ruleId").GetString());
                Assert.Equal(
                    "https://support.google.com/nonprofits/answer/117827",
                    firstFinding.GetProperty("sourceUrl").GetString());
                Assert.Equal("2026-12-09", firstFinding.GetProperty("verifiedOn").GetString());
                Assert.Equal(3, root.GetProperty("policySources").GetArrayLength());
            }
        }

        /// <summary>The JSON uses LF endings and ends with one newline.</summary>
        [Fact]
        public void Writer_Json_TwoRuns_AreIdentical()
        {
            ComplianceReport report = new ComplianceLinter(Options()).Run(Fixtures.Snapshot());
            string first = ComplianceReportWriter.ToJson(report);

            Assert.Equal(first, ComplianceReportWriter.ToJson(report));
            Assert.DoesNotContain("\r", first, StringComparison.Ordinal);
            Assert.EndsWith("\n", first, StringComparison.Ordinal);
        }

        /// <summary>A setting outside its range is refused before a run starts.</summary>
        [Fact]
        public void Linter_ThresholdOutsideItsRange_Throws()
        {
            ComplianceOptions options = Options();
            options.qualityScoreThreshold = 11;

            Assert.Throws<ArgumentException>(() => new ComplianceLinter(options));
        }

        /// <summary>A null term list is refused, because the keyword rule would have nothing to read.</summary>
        [Fact]
        public void Linter_NullBrandTerms_Throws()
        {
            ComplianceOptions options = Options();
            options.BrandTerms = null!;

            Assert.Throws<ArgumentException>(() => new ComplianceLinter(options));
        }

        /// <summary>A run with no clock is refused, because the current month comes only from the clock the caller supplies.</summary>
        [Fact]
        public void Linter_NullClock_Throws()
        {
            ComplianceOptions options = new ComplianceOptions();

            Assert.Throws<ArgumentException>(() => new ComplianceLinter(options));
        }

        /// <summary>The findings come out in the same order for the same snapshot.</summary>
        [Fact]
        public void Linter_TwoRuns_SameFindingOrder()
        {
            ComplianceLinter linter = new ComplianceLinter(Options());
            ComplianceReport first = linter.Run(Fixtures.Snapshot());
            ComplianceReport second = linter.Run(Fixtures.Snapshot());

            List<string> firstLines = new List<string>();
            for (int i = 0; i < first.Findings.Count; i++)
            {
                firstLines.Add(first.Findings[i].ToString());
            }

            List<string> secondLines = new List<string>();
            for (int i = 0; i < second.Findings.Count; i++)
            {
                secondLines.Add(second.Findings[i].ToString());
            }

            Assert.Equal(firstLines, secondLines);
        }

        private static ComplianceOptions Options()
        {
            return new ComplianceOptions { clock = new FixedClock(2026, 12, 10) };
        }
    }
}
