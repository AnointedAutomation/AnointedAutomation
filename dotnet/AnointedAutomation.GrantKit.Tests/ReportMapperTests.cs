// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Text.Json;
using AnointedAutomation.GrantKit.Bank;
using AnointedAutomation.GrantKit.Mapping;
using AnointedAutomation.GrantKit.Templates;
using AnointedAutomation.GrantKit.Trimming;
using Xunit;

namespace AnointedAutomation.GrantKit.Tests
{
    /// <summary>Covers #922: the mapper fills a funder template from the fixture program data and the bank, and
    /// reports every finding the acceptance criteria name.</summary>
    public class ReportMapperTests
    {
        /// <summary>Proves the fixture maps to 65 participants, 2 programs and the youth budget, with the fields in
        /// template order and each section id kept.</summary>
        [Fact]
        public void Map_TwoPrograms_SumsAndCountsMatch()
        {
            using JsonDocument data = JsonDocument.Parse(Fixtures.ProgramData());

            MappedReport report = ReportMapper.Map(
                TemplateLoader.FromJson(Fixtures.Template()),
                data.RootElement,
                BankWithMission("We help young people find work.", new DateTimeOffset(2026, 1, 1, 0, 0, 0, TimeSpan.Zero)),
                Options(TimeSpan.FromDays(365)));

            Assert.Equal("65", Field(report, "total-participants").Text);
            Assert.Equal("2", Field(report, "program-count").Text);
            Assert.Equal("12,000.50 USD", Field(report, "youth-budget").Text);
            Assert.Equal("summary", Field(report, "total-participants").SectionId);
            Assert.Equal("mission", report.Fields[3].FieldId);
            Assert.Equal("narrative", report.Fields[3].SectionId);
            Assert.Equal(new DateTimeOffset(2026, 12, 10, 0, 0, 0, TimeSpan.Zero), report.mappedAt);
        }

        /// <summary>Proves a missing required path is one missing-required finding that names the field and the path,
        /// and every other field still fills.</summary>
        [Fact]
        [Trait("finding", FindingCodes.MissingRequired)]
        public void Map_MissingRequiredPath_FindingNamesFieldAndPath_RestRendered()
        {
            using JsonDocument data = JsonDocument.Parse(Fixtures.ProgramData());

            MappedReport report = ReportMapper.Map(
                TemplateLoader.FromJson(Fixtures.Template()),
                data.RootElement,
                BankWithMission("We help young people find work.", new DateTimeOffset(2026, 1, 1, 0, 0, 0, TimeSpan.Zero)),
                Options(TimeSpan.FromDays(365)));

            MappingFinding finding = FindingFor(report, "evaluation", FindingCodes.MissingRequired);
            Assert.Equal("evaluation.method", finding.Path);
            Assert.Equal(FindingSeverity.Error, finding.severity);
            Assert.Null(Field(report, "evaluation").Text);
            Assert.NotEqual(string.Empty, Field(report, "total-participants").Text);
            Assert.NotEqual(string.Empty, Field(report, "mission").Text);
            Assert.Single(report.Findings);
        }

        /// <summary>Proves an 80-word bank answer over a 50-word limit is trimmed at a sentence boundary and the
        /// finding lists the removed sentence.</summary>
        [Fact]
        [Trait("finding", FindingCodes.OverLimit)]
        public void Map_OverLimitBankAnswer_TrimmedAndRemovedListed()
        {
            using JsonDocument data = JsonDocument.Parse(Fixtures.ProgramData());

            MappedReport report = ReportMapper.Map(
                NarrativeTemplate(50, LimitUnit.Words),
                data.RootElement,
                BankWithMission(EightyWords(), new DateTimeOffset(2026, 12, 10, 0, 0, 0, TimeSpan.Zero)),
                Options(TimeSpan.FromDays(365)));

            MappedField mission = Field(report, "mission");
            MappingFinding finding = FindingFor(report, "mission", FindingCodes.OverLimit);

            Assert.True(WorldCount(mission.Text) <= 50);
            Assert.EndsWith(".", mission.Text);
            Assert.Equal(FindingSeverity.Warning, finding.severity);
            Assert.Contains("Neighbours learn skills and find good work this year now.", finding.Message);
            Assert.Contains("80 words", finding.Message);
            Assert.True(mission.count <= 50);
        }

        /// <summary>Proves program-data text over a limit gets the finding and is never cut.</summary>
        [Fact]
        [Trait("finding", FindingCodes.OverLimit)]
        public void Map_OverLimitDataText_NotTrimmed_Finding()
        {
            using JsonDocument data = JsonDocument.Parse(Fixtures.ProgramData());

            MappedReport report = ReportMapper.Map(
                SingleFieldTemplate(Field("name", "Name", "organization.name", null, null, true, new Limit(5, LimitUnit.Characters))),
                data.RootElement,
                null,
                Options(TimeSpan.FromDays(365)));

            MappingFinding finding = FindingFor(report, "name", FindingCodes.OverLimit);

            Assert.Equal("Example Community Trust", Field(report, "name").Text);
            Assert.Equal(FindingSeverity.Warning, finding.severity);
            Assert.Empty(finding.RemovedSegments);
            Assert.Equal(23, Field(report, "name").count);
        }

        /// <summary>Proves a bank answer whose first sentence alone is too long is an Error finding and the answer is
        /// left untrimmed, not cut mid-sentence.</summary>
        [Fact]
        public void Map_TrimImpossible_ErrorSeverityAndUntrimmed()
        {
            using JsonDocument data = JsonDocument.Parse(Fixtures.ProgramData());
            string answer = SixtyWords();

            MappedReport report = ReportMapper.Map(
                NarrativeTemplate(50, LimitUnit.Words),
                data.RootElement,
                BankWithMission(answer, new DateTimeOffset(2026, 12, 10, 0, 0, 0, TimeSpan.Zero)),
                Options(TimeSpan.FromDays(365)));

            MappingFinding finding = FindingFor(report, "mission", FindingCodes.OverLimit);

            Assert.Equal(answer, Field(report, "mission").Text);
            Assert.Equal(FindingSeverity.Error, finding.severity);
            Assert.Equal(60, Field(report, "mission").count);
        }

        /// <summary>Proves an answer older than the stale age is a stale-answer warning and the field still fills.</summary>
        [Fact]
        [Trait("finding", FindingCodes.StaleAnswer)]
        public void Map_StaleAnswer_Finding()
        {
            using JsonDocument data = JsonDocument.Parse(Fixtures.ProgramData());

            MappedReport report = ReportMapper.Map(
                NarrativeTemplate(0, LimitUnit.None),
                data.RootElement,
                BankWithMission("We help young people find work.", new DateTimeOffset(2026, 1, 1, 0, 0, 0, TimeSpan.Zero)),
                OptionsAt(new DateTimeOffset(2027, 2, 5, 0, 0, 0, TimeSpan.Zero), TimeSpan.FromDays(365)));

            MappingFinding finding = FindingFor(report, "mission", FindingCodes.StaleAnswer);

            Assert.Equal(FindingSeverity.Warning, finding.severity);
            Assert.Contains("2026-01-01", finding.Message);
            Assert.Contains("365 days", finding.Message);
            Assert.Equal("We help young people find work.", Field(report, "mission").Text);
        }

        /// <summary>Proves several answers with one tag pick the lowest id and add an Info finding, never a silent
        /// choice.</summary>
        [Fact]
        [Trait("finding", FindingCodes.AmbiguousBankTag)]
        public void Map_AmbiguousTag_PicksLowestIdWithInfo()
        {
            InMemoryAnswerBankStore store = new InMemoryAnswerBankStore();
            DateTimeOffset created = new DateTimeOffset(2026, 12, 10, 0, 0, 0, TimeSpan.Zero);
            AnswerBank bank = new AnswerBank(store, new FixedGrantClock(created));
            bank.Add("b-mission", "Mission statement", new List<string> { "mission" }, "The second wording.", "AF", null);
            bank.Add("a-mission", "Mission statement", new List<string> { "mission" }, "The first wording.", "AF", null);
            using JsonDocument data = JsonDocument.Parse(Fixtures.ProgramData());

            MappedReport report = ReportMapper.Map(
                NarrativeTemplate(0, LimitUnit.None),
                data.RootElement,
                bank,
                Options(TimeSpan.FromDays(365)));

            Assert.Equal("The first wording.", Field(report, "mission").Text);
            Assert.Equal("a-mission", Field(report, "mission").AnswerId);
            MappingFinding finding = FindingFor(report, "mission", FindingCodes.AmbiguousBankTag);
            Assert.Equal(FindingSeverity.Info, finding.severity);
            Assert.Contains("a-mission", finding.Message);
        }

        /// <summary>Proves a transform on the wrong kind of value is a type-mismatch finding and the field stays
        /// empty.</summary>
        [Fact]
        [Trait("finding", FindingCodes.TypeMismatch)]
        public void Map_TypeMismatch_SumOnText_Finding()
        {
            using JsonDocument data = JsonDocument.Parse(Fixtures.ProgramData());

            MappedReport report = ReportMapper.Map(
                SingleFieldTemplate(Field("name-sum", "Name sum", "organization.name", null, "sum", false, null)),
                data.RootElement,
                null,
                Options(TimeSpan.FromDays(365)));

            MappingFinding finding = FindingFor(report, "name-sum", FindingCodes.TypeMismatch);

            Assert.Equal(FindingSeverity.Error, finding.severity);
            Assert.Contains("sum", finding.Message);
            Assert.Null(Field(report, "name-sum").Text);
        }

        /// <summary>Proves a bank field records the answer id, the version and the section, so a team knows what went
        /// out.</summary>
        [Fact]
        public void Map_BankField_RecordsAnswerAndVersion()
        {
            using JsonDocument data = JsonDocument.Parse(Fixtures.ProgramData());

            MappedReport report = ReportMapper.Map(
                NarrativeTemplate(0, LimitUnit.None),
                data.RootElement,
                BankWithMission("We help young people find work.", new DateTimeOffset(2026, 12, 10, 0, 0, 0, TimeSpan.Zero)),
                Options(TimeSpan.FromDays(365)));

            MappedField mission = Field(report, "mission");

            Assert.Equal("mission", mission.AnswerId);
            Assert.Equal(1, mission.answerVersion);
            Assert.Equal("tag:mission", mission.SourcePath);
            Assert.Equal("main", mission.SectionId);
        }

        /// <summary>Proves an optional path that reaches no value is a path-not-found warning and the field stays
        /// empty, not an error.</summary>
        [Fact]
        [Trait("finding", FindingCodes.PathNotFound)]
        public void Map_OptionalMissingPath_PathNotFound()
        {
            using JsonDocument data = JsonDocument.Parse(Fixtures.ProgramData());

            MappedReport report = ReportMapper.Map(
                SingleFieldTemplate(Field("website", "Website", "organization.website", null, null, false, null)),
                data.RootElement,
                null,
                Options(TimeSpan.FromDays(365)));

            MappingFinding finding = FindingFor(report, "website", FindingCodes.PathNotFound);

            Assert.Equal(FindingSeverity.Warning, finding.severity);
            Assert.Equal("organization.website", finding.Path);
            Assert.Null(Field(report, "website").Text);
        }

        /// <summary>Proves a required tag with no answer is a missing-required error that names the tag.</summary>
        [Fact]
        [Trait("finding", FindingCodes.MissingRequired)]
        public void Map_RequiredTagWithoutAnswer_MissingRequired()
        {
            AnswerBank bank = new AnswerBank(new InMemoryAnswerBankStore(), FixedClock());
            bank.Add("need", "Need statement", new List<string> { "need" }, "The need is clear.", "AF", null);
            using JsonDocument data = JsonDocument.Parse(Fixtures.ProgramData());

            MappedReport report = ReportMapper.Map(
                NarrativeTemplate(0, LimitUnit.None),
                data.RootElement,
                bank,
                Options(TimeSpan.FromDays(365)));

            MappingFinding finding = FindingFor(report, "mission", FindingCodes.MissingRequired);
            Assert.Equal("tag:mission", finding.Path);
            Assert.Equal(FindingSeverity.Error, finding.severity);
        }

        /// <summary>Proves the findings come in template order and then in code order.</summary>
        [Fact]
        public void Map_FindingsInTemplateOrderThenCodeOrder()
        {
            List<TemplateField> fields = new List<TemplateField>
            {
                Field("mission", "Mission", null, "mission", null, true, new Limit(50, LimitUnit.Words)),
                Field("evaluation", "Evaluation", "evaluation.method", null, null, true, null)
            };
            using JsonDocument data = JsonDocument.Parse(Fixtures.ProgramData());

            MappedReport report = ReportMapper.Map(
                Template(fields),
                data.RootElement,
                BankWithMission(EightyWords(), new DateTimeOffset(2026, 1, 1, 0, 0, 0, TimeSpan.Zero)),
                OptionsAt(new DateTimeOffset(2027, 2, 5, 0, 0, 0, TimeSpan.Zero), TimeSpan.FromDays(365)));

            Assert.Equal(3, report.Findings.Count);
            Assert.Equal("mission", report.Findings[0].FieldId);
            Assert.Equal(FindingCodes.OverLimit, report.Findings[0].code);
            Assert.Equal("mission", report.Findings[1].FieldId);
            Assert.Equal(FindingCodes.StaleAnswer, report.Findings[1].code);
            Assert.Equal("evaluation", report.Findings[2].FieldId);
            Assert.Equal(FindingCodes.MissingRequired, report.Findings[2].code);
        }

        /// <summary>Proves the same inputs and the same clock give byte-identical JSON.</summary>
        [Fact]
        public void Map_SameInputsAndClock_ByteIdenticalJson()
        {
            using JsonDocument data = JsonDocument.Parse(Fixtures.ProgramData());

            MappedReport first = ReportMapper.Map(
                TemplateLoader.FromJson(Fixtures.Template()),
                data.RootElement,
                BankWithMission(EightyWords(), new DateTimeOffset(2026, 1, 1, 0, 0, 0, TimeSpan.Zero)),
                Options(TimeSpan.FromDays(365)));
            MappedReport second = ReportMapper.Map(
                TemplateLoader.FromJson(Fixtures.Template()),
                data.RootElement,
                BankWithMission(EightyWords(), new DateTimeOffset(2026, 1, 1, 0, 0, 0, TimeSpan.Zero)),
                Options(TimeSpan.FromDays(365)));

            Assert.Equal(first.ToJson(), second.ToJson());
        }

        /// <summary>Proves the JSON writes the map date, the section ids, the limit and the severity.</summary>
        [Fact]
        public void ToJson_WritesDateSectionLimitAndSeverity()
        {
            using JsonDocument data = JsonDocument.Parse(Fixtures.ProgramData());

            MappedReport report = ReportMapper.Map(
                TemplateLoader.FromJson(Fixtures.Template()),
                data.RootElement,
                BankWithMission("We help young people find work.", new DateTimeOffset(2026, 12, 10, 0, 0, 0, TimeSpan.Zero)),
                Options(TimeSpan.FromDays(365)));

            using JsonDocument written = JsonDocument.Parse(report.ToJson());

            Assert.StartsWith("2026-12-10", written.RootElement.GetProperty("mappedAt").GetString());
            Assert.Equal("narrative", written.RootElement.GetProperty("fields")[3].GetProperty("sectionId").GetString());
            Assert.Equal(50, written.RootElement.GetProperty("fields")[3].GetProperty("limit").GetProperty("max").GetInt32());
            Assert.Equal("error", written.RootElement.GetProperty("findings")[0].GetProperty("severity").GetString());
            Assert.Equal("missing-required", written.RootElement.GetProperty("findings")[0].GetProperty("code").GetString());
        }

        /// <summary>Proves a map with no findings reports itself complete.</summary>
        [Fact]
        public void Map_NoFindings_IsComplete()
        {
            using JsonDocument data = JsonDocument.Parse(Fixtures.ProgramData());

            MappedReport report = ReportMapper.Map(
                SingleFieldTemplate(Field("name", "Name", "organization.name", null, null, true, null)),
                data.RootElement,
                null,
                Options(TimeSpan.FromDays(365)));

            Assert.True(report.IsComplete);
            Assert.Empty(report.Findings);
        }

        /// <summary>Proves a null bank with a bank field is refused before any field is mapped, naming that field.</summary>
        [Fact]
        public void Map_BankNullWithBankField_Throws()
        {
            using JsonDocument data = JsonDocument.Parse(Fixtures.ProgramData());

            ArgumentException error = Assert.Throws<ArgumentException>(
                () => ReportMapper.Map(
                    NarrativeTemplate(0, LimitUnit.None),
                    data.RootElement,
                    null,
                    Options(TimeSpan.FromDays(365))));

            Assert.Contains("mission", error.Message);
            Assert.Contains("bank", error.Message);
        }

        /// <summary>Proves a document that is not an object is refused, because a path reads names.</summary>
        [Fact]
        public void Map_NonObjectData_Throws()
        {
            using JsonDocument data = JsonDocument.Parse("[1, 2]");

            Assert.Throws<ArgumentException>(
                () => ReportMapper.Map(
                    SingleFieldTemplate(Field("name", "Name", "organization.name", null, null, true, null)),
                    data.RootElement,
                    null,
                    Options(TimeSpan.FromDays(365))));
        }

        /// <summary>Proves a stale age of zero or below is refused when the options are made.</summary>
        [Fact]
        public void MappingOptions_NonPositiveStale_Throws()
        {
            Assert.Throws<ArgumentOutOfRangeException>(
                () => new MappingOptions(FixedClock(), TimeSpan.Zero, WordCounting.Whitespace));
            Assert.Throws<ArgumentOutOfRangeException>(
                () => new MappingOptions(FixedClock(), TimeSpan.FromDays(-1), WordCounting.Whitespace));
        }

        /// <summary>Proves mapping options without a word-counting rule are refused.</summary>
        [Fact]
        public void MappingOptions_NoneCounting_Throws()
        {
            Assert.Throws<ArgumentException>(
                () => new MappingOptions(FixedClock(), TimeSpan.FromDays(365), WordCounting.None));
        }

        /// <summary>Proves a null template is refused, so a map always has fields to fill.</summary>
        [Fact]
        public void Map_NullTemplate_Throws()
        {
            using JsonDocument data = JsonDocument.Parse(Fixtures.ProgramData());

            Assert.Throws<ArgumentNullException>(
                () => ReportMapper.Map(null!, data.RootElement, null, Options(TimeSpan.FromDays(365))));
        }

        /// <summary>Proves null options are refused, because the clock is part of the result.</summary>
        [Fact]
        public void Map_NullOptions_Throws()
        {
            using JsonDocument data = JsonDocument.Parse(Fixtures.ProgramData());

            Assert.Throws<ArgumentNullException>(
                () => ReportMapper.Map(
                    SingleFieldTemplate(Field("name", "Name", "organization.name", null, null, true, null)),
                    data.RootElement,
                    null,
                    null!));
        }

        private static MappingOptions Options(TimeSpan staleAfter)
        {
            return new MappingOptions(FixedClock(), staleAfter, WordCounting.Whitespace);
        }

        private static MappingOptions OptionsAt(DateTimeOffset now, TimeSpan staleAfter)
        {
            return new MappingOptions(new FixedGrantClock(now), staleAfter, WordCounting.Whitespace);
        }

        private static FixedGrantClock FixedClock()
        {
            return new FixedGrantClock(new DateTimeOffset(2026, 12, 10, 0, 0, 0, TimeSpan.Zero));
        }

        private static AnswerBank BankWithMission(string text, DateTimeOffset created)
        {
            AnswerBank bank = new AnswerBank(
                new InMemoryAnswerBankStore(),
                new FixedGrantClock(created));
            bank.Add("mission", "Mission statement", new List<string> { "mission" }, text, "AF", null);
            return bank;
        }

        private static ReportTemplate NarrativeTemplate(int limit, LimitUnit unit)
        {
            List<TemplateField> fields = new List<TemplateField>();
            Limit? fieldLimit = null;
            if (limit > 0)
            {
                fieldLimit = new Limit(limit, unit);
            }
            fields.Add(Field("mission", "Mission statement", null, "mission", null, true, fieldLimit));
            return Template(fields);
        }

        private static ReportTemplate SingleFieldTemplate(TemplateField field)
        {
            List<TemplateField> fields = new List<TemplateField>();
            fields.Add(field);
            return Template(fields);
        }

        private static ReportTemplate Template(List<TemplateField> fields)
        {
            List<TemplateSection> sections = new List<TemplateSection>();
            sections.Add(new TemplateSection("main", "Main", fields));
            return new ReportTemplate("example", "Example Trust", 1, sections);
        }

        private static TemplateField Field(
            string id,
            string label,
            string? source,
            string? bankTag,
            string? transform,
            bool required,
            Limit? limit)
        {
            return new TemplateField(id, label, FieldType.Text, required, source, bankTag, transform, limit);
        }

        private static MappedField Field(MappedReport report, string id)
        {
            for (int i = 0; i < report.Fields.Count; i++)
            {
                if (string.Equals(report.Fields[i].FieldId, id, StringComparison.Ordinal))
                {
                    return report.Fields[i];
                }
            }
            throw new InvalidOperationException("The report has no field '" + id + "'.");
        }

        private static MappingFinding FindingFor(MappedReport report, string fieldId, string code)
        {
            for (int i = 0; i < report.Findings.Count; i++)
            {
                MappingFinding finding = report.Findings[i];
                if (string.Equals(finding.FieldId, fieldId, StringComparison.Ordinal)
                    && string.Equals(finding.code, code, StringComparison.Ordinal))
                {
                    return finding;
                }
            }
            throw new InvalidOperationException(
                "The report has no " + code + " finding for '" + fieldId + "'.");
        }

        private static int WorldCount(string? text)
        {
            if (text == null)
            {
                throw new InvalidOperationException("The field holds no text.");
            }
            return WordCounter.Count(text, WordCounting.Whitespace);
        }

        private static string EightyWords()
        {
            string[] beginnings = { "Youth", "Teens", "Adults", "Seniors", "Families", "Neighbours", "Partners", "Volunteers" };
            List<string> sentences = new List<string>();
            for (int i = 0; i < beginnings.Length; i++)
            {
                sentences.Add(beginnings[i] + " learn skills and find good work this year now.");
            }
            return string.Join(" ", sentences);
        }

        private static string SixtyWords()
        {
            List<string> words = new List<string>();
            for (int i = 0; i < 59; i++)
            {
                words.Add("word" + (i + 1).ToString());
            }
            words.Add("point.");
            return string.Join(" ", words);
        }
    }
}
