// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.IO;
using AnointedAutomation.AdGrantsCompliance.Import;
using AnointedAutomation.AdGrantsCompliance.Reporting;
using Xunit;

namespace AnointedAutomation.AdGrantsCompliance.Tests
{
    public sealed class RendererTests
    {
        /// <summary>The folder with the eight exports of the CLI fixture account.</summary>
        private static string AccountDirectory
        {
            get { return Path.Combine(AppContext.BaseDirectory, "Fixtures", "cli-account"); }
        }

        /// <summary>Reads one export of the CLI fixture account.</summary>
        /// <param name="name">The file name.</param>
        /// <returns>The file text.</returns>
        private static string Read(string name)
        {
            return File.ReadAllText(Path.Combine(AccountDirectory, name));
        }

        /// <summary>Builds the snapshot of the CLI fixture account.</summary>
        /// <returns>The snapshot.</returns>
        private static AccountSnapshot Snapshot()
        {
            ReportSet reports = new ReportSet();
            reports.Add(ReportType.Campaign, Read("campaigns.csv"));
            reports.Add(ReportType.AdGroup, Read("ad-groups.csv"));
            reports.Add(ReportType.Ad, Read("ads.csv"));
            reports.Add(ReportType.Keyword, Read("keywords.csv"));
            reports.Add(ReportType.SitelinkAsset, Read("sitelinks.csv"));
            reports.Add(ReportType.Conversion, Read("conversions.csv"));
            reports.Add(ReportType.MonthlyAccountStats, Read("monthly.csv"));
            reports.Add(ReportType.Location, Read("locations.csv"));
            return SnapshotBuilder.FromReports(reports);
        }

        /// <summary>The linter options with a fixed clock, so the report never depends on today.</summary>
        /// <returns>The options.</returns>
        private static ComplianceOptions Options()
        {
            return new ComplianceOptions { clock = new FixedClock(2026, 12, 10) };
        }

        /// <summary>Runs the rules of the linter over the CLI fixture account.</summary>
        /// <returns>The report.</returns>
        private static ComplianceReport Report()
        {
            return new ComplianceLinter(Options()).Run(Snapshot());
        }

        /// <summary>The rules that ran over the CLI fixture account, in run order.</summary>
        /// <returns>The rules.</returns>
        private static IReadOnlyList<AdGrantsRule> Rules()
        {
            return new ComplianceLinter(Options()).Rules;
        }

        /// <summary>Reads one golden file, so a test compares byte for byte.</summary>
        /// <param name="name">The file name.</param>
        /// <returns>The file text.</returns>
        private static string Golden(string name)
        {
            return File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Golden", name));
        }

        /// <summary>Proves the text report of the fixture account is exactly the committed golden file.</summary>
        [Fact]
        public void Text_MatchesGolden()
        {
            Assert.Equal(Golden("report.txt"), TextRenderer.Render(Report(), Rules()));
        }

        /// <summary>Proves the Markdown report of the fixture account is exactly the committed golden file.</summary>
        [Fact]
        public void Markdown_MatchesGolden()
        {
            Assert.Equal(Golden("report.md"), MarkdownRenderer.Render(Report(), Rules()));
        }

        /// <summary>Proves the JSON report of the fixture account is exactly the committed golden file.</summary>
        [Fact]
        public void Json_MatchesGolden()
        {
            Assert.Equal(Golden("report.json"), ComplianceReportWriter.ToJson(Report()));
        }

        /// <summary>Proves the SARIF report of the fixture account is exactly the committed golden file.</summary>
        [Fact]
        public void Sarif_MatchesGolden()
        {
            Assert.Equal(Golden("report.sarif"), SarifRenderer.Render(Report(), Rules()));
        }

        /// <summary>Proves an info finding becomes the SARIF level note, which is the level the format gives a hint.</summary>
        [Fact]
        public void Sarif_LevelsMapped()
        {
            List<AdGrantsFinding> findings = new List<AdGrantsFinding>
            {
                new AdGrantsFinding(
                    "account-ctr",
                    AdGrantSeverity.Info,
                    "The account is close to the line.",
                    PolicySources.AccountManagement,
                    FindingConfidence.Confirmed,
                    "2026-11"),
            };
            ComplianceReport report = new ComplianceReport(findings.AsReadOnly());

            string sarif = SarifRenderer.Render(report, Rules());

            Assert.Contains("\"level\": \"note\"", sarif, StringComparison.Ordinal);
            Assert.Contains("\"ruleId\": \"account-ctr\"", sarif, StringComparison.Ordinal);
        }

        /// <summary>Proves the Markdown report carries the note of a rule the policy text does not confirm.</summary>
        [Fact]
        public void Markdown_UnconfirmedRule_HasNote()
        {
            string markdown = MarkdownRenderer.Render(Report(), Rules());

            Assert.Contains(MarkdownRenderer.UnconfirmedNote, markdown, StringComparison.Ordinal);
            Assert.Contains("(structure.ads-per-ad-group)", markdown, StringComparison.Ordinal);
        }
    }
}
