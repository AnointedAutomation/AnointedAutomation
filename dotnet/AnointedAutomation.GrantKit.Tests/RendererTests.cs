// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using AnointedAutomation.GrantKit.Mapping;
using AnointedAutomation.GrantKit.Rendering;
using AnointedAutomation.GrantKit.Templates;
using Xunit;

namespace AnointedAutomation.GrantKit.Tests
{
    public sealed class RendererTests
    {

        /// <summary>Every renderer gives the same bytes on a second run, with LF line endings only.</summary>
        [Fact]
        public void EachRenderer_TwoRuns_ByteIdentical()
        {
            ReportTemplate template = RendererFixture.Template();
            MappedReport report = RendererFixture.Report();
            IReportRenderer[] renderers =
            {
                new MarkdownRenderer(),
                new TextRenderer(),
                new JsonRenderer(),
            };

            for (int i = 0; i < renderers.Length; i++)
            {
                string first = renderers[i].Render(template, report);
                string second = renderers[i].Render(template, report);
                Assert.Equal(first, second);
                Assert.DoesNotContain("\r", first, StringComparison.Ordinal);
                Assert.EndsWith("\n", first, StringComparison.Ordinal);
                Assert.DoesNotContain("\n\n\n", first, StringComparison.Ordinal);
            }
        }

        /// <summary>The JSON output is exactly the committed golden file.</summary>
        [Fact]
        public void Json_MatchesGolden()
        {
            string expected = ReadGolden("report.json");
            string actual = new JsonRenderer().Render(RendererFixture.Template(), RendererFixture.Report());

            Assert.Equal(expected, actual);
        }

        /// <summary>The JSON parses, and its summary counts the filled and missing template fields.</summary>
        [Fact]
        public void Json_ParsesAndHasSummaryCounts()
        {
            string json = new JsonRenderer().Render(RendererFixture.Template(), RendererFixture.Report());
            using (JsonDocument document = JsonDocument.Parse(json))
            {
                JsonElement summary = document.RootElement.GetProperty("summary");
                Assert.Equal(3, summary.GetProperty("filled").GetInt32());
                Assert.Equal(2, summary.GetProperty("missing").GetInt32());
                Assert.Equal(1, summary.GetProperty("overLimit").GetInt32());
            }
        }

        /// <summary>An answer id needs its version, because the summary reports which version filled the field.</summary>
        [Fact]
        public void MappedField_AnswerIdWithoutVersion_Throws()
        {
            Assert.Throws<ArgumentException>(
                () => new MappedField(
                    "mission",
                    "organization",
                    "We serve.",
                    null,
                    "mission-statement",
                    null,
                    null,
                    null));
        }

        /// <summary>A blank field text is refused; a missing field is null, never blank.</summary>
        [Fact]
        public void MappedField_BlankText_Throws()
        {
            Assert.Throws<ArgumentException>(
                () => new MappedField("mission", "organization", " ", null, null, null, null, null));
        }

        /// <summary>An invalid answer id is refused, as every id in the kit is.</summary>
        [Fact]
        public void MappedField_InvalidAnswerId_Throws()
        {
            Assert.Throws<ArgumentException>(
                () => new MappedField("mission", "organization", "We serve.", null, "Mission Statement", 1, null, null));
        }

        /// <summary>A version without an answer id is refused, because no answer filled the field.</summary>
        [Fact]
        public void MappedField_VersionWithoutAnswerId_Throws()
        {
            Assert.Throws<ArgumentException>(
                () => new MappedField("mission", "organization", "We serve.", null, null, 2, null, null));
        }

        /// <summary>A field id used twice in one report is refused, so a finding always names one field.</summary>
        [Fact]
        public void MappedReport_DuplicateFieldId_Throws()
        {
            List<MappedField> fields = new List<MappedField>
            {
                new MappedField("mission", "organization", "We serve.", null, null, null, null, null),
                new MappedField("mission", "organization", "We serve still.", null, null, null, null, null),
            };

            Assert.Throws<ArgumentException>(
                () => new MappedReport("foundation-annual", RendererFixture.MappedAt, fields, new List<MappingFinding>()));
        }
        /// <summary>The Markdown output is exactly the committed golden file.</summary>
        [Fact]
        public void Markdown_MatchesGolden()
        {
            string expected = ReadGolden("report.md");
            string actual = new MarkdownRenderer().Render(RendererFixture.Template(), RendererFixture.Report());

            Assert.Equal(expected, actual);
        }

        /// <summary>Every finding appears as its readable line, with severity, code, message and field id.</summary>
        [Fact]
        public void Markdown_Summary_HoldsEveryFinding()
        {
            string markdown = new MarkdownRenderer().Render(RendererFixture.Template(), RendererFixture.Report());

            Assert.Contains(
                "- [Error] missing-required: Field 'evaluation' is required and has no text. (evaluation)",
                markdown,
                StringComparison.Ordinal);
        }

        /// <summary>Every limited field appears in the summary table with its count, maximum and unit.</summary>
        [Fact]
        public void Markdown_Summary_HoldsTheLimitTable()
        {
            string markdown = new MarkdownRenderer().Render(RendererFixture.Template(), RendererFixture.Report());

            Assert.Contains("| mission | 36 | 25 | words |", markdown, StringComparison.Ordinal);
        }

        /// <summary>A missing field is null text in JSON and the literal Missing line in Markdown and text.</summary>
        [Fact]
        public void Render_MissingField_UsesNullAndTheLiteralLine()
        {
            string json = new JsonRenderer().Render(RendererFixture.Template(), RendererFixture.Report());
            string markdown = new MarkdownRenderer().Render(RendererFixture.Template(), RendererFixture.Report());
            string text = new TextRenderer().Render(RendererFixture.Template(), RendererFixture.Report());

            Assert.Contains("\"text\": null", json, StringComparison.Ordinal);
            Assert.Contains("Missing: Outcomes and evaluation (evaluation)", markdown, StringComparison.Ordinal);
            Assert.Contains("Missing: Outcomes and evaluation (evaluation)", text, StringComparison.Ordinal);
        }

        /// <summary>No renderer writes a mustache or a brace followed by a field id, so no placeholder is left unresolved.</summary>
        [Fact]
        public void Render_NoPlaceholderBraces()
        {
            ReportTemplate template = RendererFixture.Template();
            IReportRenderer[] renderers =
            {
                new MarkdownRenderer(),
                new TextRenderer(),
                new JsonRenderer(),
            };

            for (int i = 0; i < renderers.Length; i++)
            {
                string output = renderers[i].Render(template, RendererFixture.Report());
                Assert.DoesNotContain("{{", output, StringComparison.Ordinal);
                for (int j = 0; j < template.Sections.Count; j++)
                {
                    for (int k = 0; k < template.Sections[j].Fields.Count; k++)
                    {
                        string fieldId = template.Sections[j].Fields[k].Id;
                        Assert.DoesNotContain("{" + fieldId, output, StringComparison.Ordinal);
                    }
                }
            }
        }

        /// <summary>A null template or a null report is refused by every renderer.</summary>
        [Fact]
        public void Render_NullInput_Throws()
        {
            IReportRenderer[] renderers =
            {
                new MarkdownRenderer(),
                new TextRenderer(),
                new JsonRenderer(),
            };

            for (int i = 0; i < renderers.Length; i++)
            {
                Assert.Throws<ArgumentNullException>(
                    () => renderers[i].Render(null!, RendererFixture.Report()));
                Assert.Throws<ArgumentNullException>(
                    () => renderers[i].Render(RendererFixture.Template(), null!));
            }
        }

        /// <summary>A report field the template does not have is refused, because its label and limit are unknown.</summary>
        [Fact]
        public void Render_ReportFieldNotInTemplate_Throws()
        {
            List<MappedField> fields = new List<MappedField>(RendererFixture.Report().Fields)
            {
                new MappedField("extra-field", "results", "Extra text", null, null, null, null, null),
            };
            MappedReport report = new MappedReport(
                "foundation-annual",
                RendererFixture.MappedAt,
                fields,
                RendererFixture.Report().Findings);

            ArgumentException error = Assert.Throws<ArgumentException>(
                () => new TextRenderer().Render(RendererFixture.Template(), report));

            Assert.Contains("extra-field", error.Message, StringComparison.Ordinal);
        }

        /// <summary>A report made from another template is refused, and the message names both ids.</summary>
        [Fact]
        public void Render_TemplateIdMismatch_Throws()
        {
            MappedReport other = new MappedReport(
                "other-template",
                RendererFixture.MappedAt,
                RendererFixture.Report().Fields,
                RendererFixture.Report().Findings);

            ArgumentException error = Assert.Throws<ArgumentException>(
                () => new MarkdownRenderer().Render(RendererFixture.Template(), other));

            Assert.Contains("other-template", error.Message, StringComparison.Ordinal);
            Assert.Contains("foundation-annual", error.Message, StringComparison.Ordinal);
        }

        /// <summary>The report summary counts a field with an over-limit finding, whatever its text.</summary>
        [Fact]
        public void Summary_Build_CountsOverLimitFields()
        {
            ReportSummary summary = ReportSummary.Build(RendererFixture.Template(), RendererFixture.Report());

            Assert.Equal(1, summary.overLimit);
        }

        /// <summary>The Markdown summary lists the missing field ids under Missing and the over-limit ids under Over limit.</summary>
        [Fact]
        public void Summary_ListsMissingAndOverLimitIds()
        {
            string markdown = new MarkdownRenderer().Render(RendererFixture.Template(), RendererFixture.Report());
            int missingStart = markdown.IndexOf("### Missing\n", StringComparison.Ordinal);
            int overStart = markdown.IndexOf("### Over limit\n", StringComparison.Ordinal);
            int limitsStart = markdown.IndexOf("### Limits\n", StringComparison.Ordinal);
            string missingBlock = markdown.Substring(missingStart, overStart - missingStart);
            string overBlock = markdown.Substring(overStart, limitsStart - overStart);

            Assert.Contains("- evaluation", missingBlock, StringComparison.Ordinal);
            Assert.Contains("- budget", missingBlock, StringComparison.Ordinal);
            Assert.Contains("- mission", overBlock, StringComparison.Ordinal);
        }

        /// <summary>The plain text output is exactly the committed golden file.</summary>
        [Fact]
        public void Text_MatchesGolden()
        {
            string expected = ReadGolden("report.txt");
            string actual = new TextRenderer().Render(RendererFixture.Template(), RendererFixture.Report());

            Assert.Equal(expected, actual);
        }

        private static string ReadGolden(string fileName)
        {
            string path = Path.Combine(AppContext.BaseDirectory, "Fixtures", "golden", fileName);
            return File.ReadAllText(path);
        }
    }
}
