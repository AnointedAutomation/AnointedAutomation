// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Globalization;
using System.IO;
using System.Text.Json;
using AnointedAutomation.GrantKit.Bank;
using AnointedAutomation.GrantKit.Mapping;
using AnointedAutomation.GrantKit.Profile;
using AnointedAutomation.GrantKit.Rendering;
using AnointedAutomation.GrantKit.Templates;
using AnointedAutomation.GrantKit.Trimming;
using Xunit;

namespace AnointedAutomation.GrantKit.Tests
{
    /// <summary>Covers #879: the bank, the trimmer, the JSON and YAML loaders, the mapper and the Markdown renderer run
    /// as one pipeline over every template and every invented organization, and the output never changes between
    /// runs.</summary>
    public class EndToEndTests
    {
        private static readonly DateTimeOffset Now = new DateTimeOffset(2026, 6, 1, 0, 0, 0, TimeSpan.Zero);

        /// <summary>Proves the whole pipeline writes exactly the reviewed golden file for the JSON foundation template
        /// and the first organization.</summary>
        [Theory]
        [InlineData("foundation-report.json", "example-youth-mission")]
        [InlineData("foundation-report.json", "small-church")]
        [InlineData("government-progress.json", "example-youth-mission")]
        [InlineData("government-progress.json", "small-church")]
        [InlineData("faith-community-grant.yaml", "example-youth-mission")]
        [InlineData("faith-community-grant.yaml", "small-church")]
        public void Pipeline_MatchesGolden(string templateFile, string organization)
        {
            string expected = Fixtures.Golden(GoldenName(templateFile, organization));

            string actual = Run(templateFile, organization).Markdown;

            Assert.Equal(expected, actual);
        }

        /// <summary>Proves two runs of the pipeline on the same template, organization, bank and clock give byte-identical
        /// Markdown and byte-identical report JSON.</summary>
        [Theory]
        [InlineData("foundation-report.json", "example-youth-mission")]
        [InlineData("foundation-report.json", "small-church")]
        [InlineData("government-progress.json", "example-youth-mission")]
        [InlineData("government-progress.json", "small-church")]
        [InlineData("faith-community-grant.yaml", "example-youth-mission")]
        [InlineData("faith-community-grant.yaml", "small-church")]
        public void Pipeline_TwoRuns_ByteIdentical(string templateFile, string organization)
        {
            Pipeline first = Run(templateFile, organization);
            Pipeline second = Run(templateFile, organization);

            Assert.Equal(first.Markdown, second.Markdown);
            Assert.Equal(first.Report.ToJson(), second.Report.ToJson());
        }

        /// <summary>Proves a retired answer never fills a field and never reaches the report or the Markdown, even
        /// when another answer for its tag is also gone.</summary>
        [Fact]
        public void Pipeline_RetiredAnswerNeverUsed()
        {
            string[][] cases =
            {
                new string[] { "foundation-report.json", "example-youth-mission" },
                new string[] { "foundation-report.json", "small-church" },
                new string[] { "government-progress.json", "example-youth-mission" },
                new string[] { "government-progress.json", "small-church" },
                new string[] { "faith-community-grant.yaml", "example-youth-mission" },
                new string[] { "faith-community-grant.yaml", "small-church" },
            };
            for (int i = 0; i < cases.Length; i++)
            {
                Pipeline pipeline = Run(cases[i][0], cases[i][1]);

                Assert.DoesNotContain("retired-mission-draft", pipeline.Markdown, StringComparison.Ordinal);
                Assert.DoesNotContain("retired-mission-draft", pipeline.Report.ToJson(), StringComparison.Ordinal);
                for (int f = 0; f < pipeline.Report.Fields.Count; f++)
                {
                    Assert.NotEqual("retired-mission-draft", pipeline.Report.Fields[f].AnswerId);
                }
            }
        }

        private static Pipeline Run(string templateFile, string organization)
        {
            FixedGrantClock clock = new FixedGrantClock(Now);
            AnswerBank bank = AnswerBankJson.Import(
                Fixtures.Bank(),
                new InMemoryAnswerBankStore(),
                clock);
            string templateText = Fixtures.Template(templateFile);
            ReportTemplate template;
            if (string.Equals(Path.GetExtension(templateFile), ".yaml", StringComparison.Ordinal))
            {
                template = TemplateLoader.FromYaml(templateText);
            }
            else
            {
                template = TemplateLoader.FromJson(templateText);
            }
            OrgProfile profile = OrgProfileJson.Load(Fixtures.Profile(organization));
            MappingOptions options = new MappingOptions(clock, TimeSpan.FromDays(365), WordCounting.Whitespace);
            using (JsonDocument data = JsonDocument.Parse(Fixtures.ProgramData(organization)))
            {
                MappedReport report = ReportMapper.Map(
                    template,
                    data.RootElement,
                    profile,
                    bank,
                    options);
                string markdown = new MarkdownRenderer().Render(template, report);
                Assert.Equal(Now, report.mappedAt);
                return new Pipeline(report, markdown);
            }
        }

        private static string GoldenName(string templateFile, string organization)
        {
            return "e2e-"
                + Path.GetFileNameWithoutExtension(templateFile)
                + "-"
                + organization
                + ".md";
        }

        private sealed class Pipeline
        {
            internal Pipeline(MappedReport report, string markdown)
            {
                Report = report;
                Markdown = markdown;
            }

            internal MappedReport Report { get; }

            internal string Markdown { get; }
        }
    }
}
