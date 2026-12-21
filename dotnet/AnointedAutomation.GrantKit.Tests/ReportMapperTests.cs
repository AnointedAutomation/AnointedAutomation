// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using AnointedAutomation.GrantKit.Bank;
using AnointedAutomation.GrantKit.Mapping;
using AnointedAutomation.GrantKit.Templates;
using AnointedAutomation.GrantKit.Trimming;
using Xunit;

namespace AnointedAutomation.GrantKit.Tests
{
    /// <summary>
    /// Tests the plain program data mapper of #922: it fills every field from the program data or a bank answer, trims
    /// a bank answer to the funder's limit, and reports every missing, mistyped, over-limit or stale value as a
    /// finding without stopping the report.
    /// </summary>
    public sealed class ReportMapperTests
    {
        private const string ProgramData =
            "{ \"program\": { \"participants\": [40, 25], \"programs\": [\"pantry\", \"tutoring\"] },"
            + " \"finance\": { \"youthBudget\": 12000.5 },"
            + " \"evaluation\": { \"method\": \"Pre and post surveys.\" } }";

        private static readonly DateTimeOffset ClockNow = new DateTimeOffset(2026, 6, 1, 0, 0, 0, TimeSpan.Zero);

        /// <summary>Proves mapping options without a word-counting rule are refused.</summary>
        [Fact]
        public void MappingOptions_NoneCounting_Throws()
        {
            Assert.Throws<ArgumentException>(
                () => new MappingOptions(new FixedGrantClock(ClockNow), TimeSpan.FromDays(365), WordCounting.None));
        }

        /// <summary>Proves the stale window must be positive, so a run cannot treat every answer as stale by accident.</summary>
        [Fact]
        public void MappingOptions_NonPositiveStale_Throws()
        {
            IGrantClock clock = new FixedGrantClock(ClockNow);

            Assert.Throws<ArgumentException>(() => new MappingOptions(clock, TimeSpan.Zero, WordCounting.Whitespace));
            Assert.Throws<ArgumentException>(() => new MappingOptions(clock, TimeSpan.FromDays(-1), WordCounting.Whitespace));
        }

        /// <summary>
        /// Proves two answers with the same tag never pick silently: the lowest id fills the field and an info finding
        /// names the ambiguity.
        /// </summary>
        [Fact]
        [Trait("finding", FindingCodes.AmbiguousBankTag)]
        public void Map_AmbiguousTag_PicksLowestIdWithInfo()
        {
            InMemoryAnswerBankStore store = new InMemoryAnswerBankStore();
            store.Save(Answer("mission-b", "The second mission."));
            store.Save(Answer("mission-a", "The first mission."));

            MappedReport report = MapFixture(programData: ProgramData, bank: Bank(store), options: Options());

            MappedField mission = Field(report, "mission");
            Assert.Equal("The first mission.", mission.Text);
            Assert.Equal("mission-a", mission.AnswerId);
            MappingFinding finding = Assert.Single(report.Findings);
            Assert.Equal(FindingCodes.AmbiguousBankTag, finding.Code);
            Assert.Equal(FindingSeverity.Info, finding.severity);
            Assert.Equal("mission", finding.FieldId);
        }

        /// <summary>Proves a bank field records the answer id, the version and the section, so a team knows what went
        /// out.</summary>
        [Fact]
        public void Map_BankField_RecordsAnswerAndVersion()
        {
            InMemoryAnswerBankStore store = new InMemoryAnswerBankStore();
            store.Save(Answer("mission", "We help young people find work."));

            MappedReport report = ReportMapper.Map(
                BankTemplate(50),
                Root("{}"),
                Bank(store),
                Options());

            MappedField mission = Field(report, "mission");

            Assert.Equal("mission", mission.AnswerId);
            Assert.Equal(1, mission.answerVersion);
            Assert.Null(mission.SourcePath);
            Assert.Equal("main", mission.SectionId);
        }

        /// <summary>Proves a template with a bank tag is refused up front when the map has no answer bank.</summary>
        [Fact]
        public void Map_BankNullWithBankField_Throws()
        {
            ArgumentException error = Assert.Throws<ArgumentException>(
                () => MapFixture(programData: ProgramData, bank: null, options: Options()));

            Assert.Contains("mission", error.Message, StringComparison.Ordinal);
        }

        /// <summary>
        /// Proves a named transform with a denominator path runs in this mapper too: a filtered source path
        /// divided by every participant gives Youth's share, 61.5, with no findings.
        /// </summary>
        [Fact]
        public void Map_FilteredPercent_WritesShareOfAll()
        {
            string json = "{ \"schemaVersion\": 1, \"id\": \"percent-template\", \"name\": \"Percent template\","
                + " \"sections\": [ { \"id\": \"main\", \"title\": \"Main\", \"fields\": ["
                + " { \"id\": \"share\", \"label\": \"Youth share\", \"type\": \"number\", \"required\": true,"
                + " \"source\": \"programs[name=Youth].participants\","
                + " \"transform\": \"percent:programs[*].participants\" } ] } ] }";

            MappedReport report = ReportMapper.Map(
                TemplateLoader.FromJson(json),
                Root("{ \"programs\": [ { \"name\": \"Youth\", \"participants\": 40 },"
                    + " { \"name\": \"Seniors\", \"participants\": 25 } ] }"),
                null,
                Options());

            Assert.Equal("61.5", Field(report, "share").Text);
            Assert.Empty(report.Findings);
        }

        /// <summary>
        /// Proves a required filter path that matches no program is one missing-required error naming the field
        /// and the original path.
        /// </summary>
        [Fact]
        public void Map_FilterPathWithoutMatch_MissingRequiredNamesPath()
        {
            using JsonDocument fixture = JsonDocument.Parse(Fixtures.ProgramData());
            List<TemplateField> fields = new List<TemplateField>
            {
                Field("teens", "Teens served", "programs[name=Teens].participants", null, null, true, null),
            };

            MappedReport report = ReportMapper.Map(Template(fields), fixture.RootElement, null, Options());

            MappingFinding finding = Assert.Single(report.Findings);
            Assert.Equal(FindingCodes.MissingRequired, finding.Code);
            Assert.Equal("teens", finding.FieldId);
            Assert.Equal("programs[name=Teens].participants", finding.Path);
        }

        /// <summary>Proves the findings come in template order and then in code order.</summary>
        [Fact]
        public void Map_FindingsInTemplateOrderThenCodeOrder()
        {
            List<TemplateField> fields = new List<TemplateField>
            {
                Field("mission", "Mission", null, "mission", null, true, new Limit(50, LimitUnit.Words)),
                Field("evaluation", "Evaluation", "evaluation.method", null, null, true, null),
            };
            InMemoryAnswerBankStore store = new InMemoryAnswerBankStore();
            store.Save(Answer(
                "mission",
                Words(80, "word"),
                new DateTimeOffset(2026, 1, 1, 0, 0, 0, TimeSpan.Zero)));

            MappedReport report = ReportMapper.Map(
                Template(fields),
                Root("{}"),
                Bank(store),
                new MappingOptions(
                    new FixedGrantClock(new DateTimeOffset(2027, 2, 5, 0, 0, 0, TimeSpan.Zero)),
                    TimeSpan.FromDays(365),
                    WordCounting.Whitespace));

            Assert.Equal(3, report.Findings.Count);
            Assert.Equal("mission", report.Findings[0].FieldId);
            Assert.Equal(FindingCodes.OverLimit, report.Findings[0].Code);
            Assert.Equal("mission", report.Findings[1].FieldId);
            Assert.Equal(FindingCodes.StaleAnswer, report.Findings[1].Code);
            Assert.Equal("evaluation", report.Findings[2].FieldId);
            Assert.Equal(FindingCodes.MissingRequired, report.Findings[2].Code);
        }

        /// <summary>
        /// Proves source paths with a filter or [*] work without a transform: the two-program fixture joins both
        /// program names and reads Youth's participants, so the path grammar applies to every source field.
        /// </summary>
        [Fact]
        public void Map_FixtureSelectorPathsWithoutTransform_ResolveValues()
        {
            using JsonDocument fixture = JsonDocument.Parse(Fixtures.ProgramData());
            List<TemplateField> fields = new List<TemplateField>
            {
                Field("programs", "Programs", "programs[*].name", null, null, true, null),
                Field("youth-participants", "Youth participants", "programs[name=Youth].participants", null, null, true, null),
            };

            MappedReport report = ReportMapper.Map(Template(fields), fixture.RootElement, null, Options());

            Assert.Equal("Youth, Seniors", Field(report, "programs").Text);
            Assert.Equal("40", Field(report, "youth-participants").Text);
            Assert.Empty(report.Findings);
        }

        /// <summary>
        /// Proves a required field whose source path is absent is one missing-required error naming the field and the
        /// path, while every other field still renders.
        /// </summary>
        [Fact]
        [Trait("finding", FindingCodes.MissingRequired)]
        public void Map_MissingRequiredPath_FindingNamesFieldAndPath_RestRendered()
        {
            InMemoryAnswerBankStore store = new InMemoryAnswerBankStore();
            store.Save(Answer("mission", "We feed our neighbors."));
            string data = "{ \"program\": { \"participants\": [40, 25], \"programs\": [\"pantry\", \"tutoring\"] },"
                + " \"finance\": { \"youthBudget\": 12000.5 } }";

            MappedReport report = MapFixture(programData: data, bank: Bank(store), options: Options());

            MappingFinding finding = Assert.Single(report.Findings);
            Assert.Equal(FindingCodes.MissingRequired, finding.Code);
            Assert.Equal(FindingSeverity.Error, finding.severity);
            Assert.Equal("evaluation", finding.FieldId);
            Assert.Equal("evaluation.method", finding.Path);
            Assert.Equal("65", Field(report, "total-participants").Text);
            Assert.Equal("2", Field(report, "program-count").Text);
            Assert.Equal("12,000.50 USD", Field(report, "youth-budget").Text);
            Assert.Equal("We feed our neighbors.", Field(report, "mission").Text);
            Assert.Null(Field(report, "evaluation").Text);
        }

        /// <summary>Proves a map with no findings reports no findings and still fills every field.</summary>
        [Fact]
        public void Map_NoFindings_HasNoFindings()
        {
            using JsonDocument data = JsonDocument.Parse(Fixtures.ProgramData());

            MappedReport report = ReportMapper.Map(
                SingleFieldTemplate(Field("name", "Name", "organization.name", null, null, true, null)),
                data.RootElement,
                null,
                Options());

            Assert.Empty(report.Findings);
            Assert.Equal("Grace Table", Field(report, "name").Text);
        }

        /// <summary>Proves program data that is not a JSON object is refused before any field is mapped.</summary>
        [Fact]
        public void Map_NonObjectData_Throws()
        {
            Assert.Throws<ArgumentException>(
                () => ReportMapper.Map(SumTemplate(), Root("[1, 2]"), null, Options()));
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

        /// <summary>Proves a null template is refused, so a map always has fields to fill.</summary>
        [Fact]
        public void Map_NullTemplate_Throws()
        {
            using JsonDocument data = JsonDocument.Parse(Fixtures.ProgramData());

            Assert.Throws<ArgumentNullException>(
                () => ReportMapper.Map(null!, data.RootElement, null, Options()));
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
                Options());

            MappingFinding finding = FindingFor(report, "website", FindingCodes.PathNotFound);

            Assert.Equal(FindingSeverity.Warning, finding.severity);
            Assert.Equal("organization.website", finding.Path);
            Assert.Null(Field(report, "website").Text);
        }

        /// <summary>
        /// Proves an over-limit bank answer is trimmed to the limit and the warning lists every removed segment, so
        /// nothing disappears from the answer without a record.
        /// </summary>
        [Fact]
        [Trait("finding", FindingCodes.OverLimit)]
        public void Map_OverLimitBankAnswer_TrimmedAndRemovedListed()
        {
            string first = Words(40, "first");
            string second = Words(40, "second") + ".";
            InMemoryAnswerBankStore store = new InMemoryAnswerBankStore();
            store.Save(Answer("mission", first + ". " + second));

            MappedReport report = MapFixture(programData: ProgramData, bank: Bank(store), options: Options());

            string mission = TextOf(report, "mission");
            Assert.True(WordCounter.Count(mission, WordCounting.Whitespace) <= 50);
            MappingFinding finding = Assert.Single(report.Findings);
            Assert.Equal(FindingCodes.OverLimit, finding.Code);
            Assert.Equal(FindingSeverity.Warning, finding.severity);
            Assert.Contains(second, finding.Message, StringComparison.Ordinal);
        }

        /// <summary>
        /// Proves program data text over the limit keeps its full text and adds the warning, because a number or a name
        /// must never be cut.
        /// </summary>
        [Fact]
        public void Map_OverLimitDataText_NotTrimmed_Finding()
        {
            MappedReport report = MapSourceTemplate(
                limitWords: 3,
                programData: "{ \"outcomes\": \"We feed hungry neighbors every Saturday\" }");

            Assert.Equal("We feed hungry neighbors every Saturday", Field(report, "outcomes").Text);
            MappingFinding finding = Assert.Single(report.Findings);
            Assert.Equal(FindingCodes.OverLimit, finding.Code);
            Assert.Equal(FindingSeverity.Warning, finding.severity);
            Assert.Equal("outcomes", finding.Path);
        }

        /// <summary>Proves a required tag with no answer is a missing-required error that names the field.</summary>
        [Fact]
        [Trait("finding", FindingCodes.MissingRequired)]
        public void Map_RequiredTagWithoutAnswer_MissingRequired()
        {
            InMemoryAnswerBankStore store = new InMemoryAnswerBankStore();
            store.Save(new Answer(
                "need",
                "Need statement",
                new List<string> { "need" },
                new List<AnswerVersion> { new AnswerVersion(1, "The need is clear.", "staff", ClockNow, null) },
                1,
                false));

            MappedReport report = ReportMapper.Map(
                BankTemplate(0),
                Root("{}"),
                Bank(store),
                Options());

            MappingFinding finding = FindingFor(report, "mission", FindingCodes.MissingRequired);
            Assert.Null(finding.Path);
            Assert.Equal(FindingSeverity.Error, finding.severity);
        }

        /// <summary>
        /// Proves the same inputs and the same clock give byte-identical JSON, so a report can be compared and stored.
        /// </summary>
        [Fact]
        public void Map_SameInputsAndClock_ByteIdenticalJson()
        {
            InMemoryAnswerBankStore store = new InMemoryAnswerBankStore();
            store.Save(Answer("mission", "We feed our neighbors."));

            MappedReport first = MapFixture(programData: ProgramData, bank: Bank(store), options: Options());
            MappedReport second = MapFixture(programData: ProgramData, bank: Bank(store), options: Options());

            Assert.Equal(first.ToJson(), second.ToJson());
            Assert.Contains("\"mappedAt\": \"2026-06-01T00:00:00Z\"", first.ToJson(), StringComparison.Ordinal);
        }

        /// <summary>
        /// Proves an answer older than the stale window still fills the field and adds a stale-answer warning.
        /// </summary>
        [Fact]
        [Trait("finding", FindingCodes.StaleAnswer)]
        public void Map_StaleAnswer_Finding()
        {
            InMemoryAnswerBankStore store = new InMemoryAnswerBankStore();
            store.Save(Answer("mission", "We feed our neighbors.", new DateTimeOffset(2025, 1, 1, 0, 0, 0, TimeSpan.Zero)));

            MappedReport report = MapFixture(programData: ProgramData, bank: Bank(store), options: Options());

            Assert.Equal("We feed our neighbors.", Field(report, "mission").Text);
            MappingFinding finding = Assert.Single(report.Findings);
            Assert.Equal(FindingCodes.StaleAnswer, finding.Code);
            Assert.Equal(FindingSeverity.Warning, finding.severity);
        }

        /// <summary>
        /// Proves a transform with nothing to transform, such as a sum over an empty list, is a missing-required error
        /// for a required field, not a type error.
        /// </summary>
        [Fact]
        public void Map_TransformNoValue_ReportsMissingRequired()
        {
            MappedReport report = ReportMapper.Map(
                SumTemplate(),
                Root("{ \"value\": [] }"),
                null,
                Options());

            Assert.Null(Field(report, "total").Text);
            MappingFinding finding = Assert.Single(report.Findings);
            Assert.Equal(FindingCodes.MissingRequired, finding.Code);
            Assert.Equal(FindingSeverity.Error, finding.severity);
            Assert.Equal("total", finding.FieldId);
            Assert.Equal("value", finding.Path);
        }

        /// <summary>
        /// Proves a bank answer whose first sentence alone is over the limit is an over-limit error and stays
        /// untrimmed, because cutting it would lose meaning.
        /// </summary>
        [Fact]
        public void Map_TrimImpossible_ErrorSeverityAndUntrimmed()
        {
            string answer = Words(60, "sentence") + ".";
            InMemoryAnswerBankStore store = new InMemoryAnswerBankStore();
            store.Save(Answer("mission", answer));

            MappedReport report = ReportMapper.Map(
                BankTemplate(limitWords: 50),
                Root("{}"),
                Bank(store),
                Options());

            Assert.Equal(answer, Field(report, "mission").Text);
            MappingFinding finding = Assert.Single(report.Findings);
            Assert.Equal(FindingCodes.OverLimit, finding.Code);
            Assert.Equal(FindingSeverity.Error, finding.severity);
        }

        /// <summary>
        /// Proves the shared two-program fixture fills a template with hand-computed values: participants sum to
        /// 65, programs count 2 and the program budgets sum to 20000.75.
        /// </summary>
        [Fact]
        public void Map_TwoProgramFixture_SumsAndCountsMatch()
        {
            using JsonDocument fixture = JsonDocument.Parse(Fixtures.ProgramData());
            List<TemplateField> fields = new List<TemplateField>
            {
                Field("participants", "Participants", "programs[*].participants", null, "sum", true, null),
                Field("program-count", "Programs", "programs", null, "count", true, null),
                Field("budget", "Budget", "programs[*].budget", null, "sum", true, null),
            };

            MappedReport report = ReportMapper.Map(Template(fields), fixture.RootElement, null, Options());

            Assert.Equal("65", Field(report, "participants").Text);
            Assert.Equal("2", Field(report, "program-count").Text);
            Assert.Equal("20000.75", Field(report, "budget").Text);
            Assert.Empty(report.Findings);
        }

        /// <summary>
        /// Proves the two transforms read the program data as the funder asks: the participant list sums to 65, the
        /// program list counts 2 and the youth budget is written as invariant money.
        /// </summary>
        [Fact]
        public void Map_TwoPrograms_SumsAndCountsMatch()
        {
            InMemoryAnswerBankStore store = new InMemoryAnswerBankStore();
            store.Save(Answer("mission", "We feed our neighbors."));

            MappedReport report = MapFixture(programData: ProgramData, bank: Bank(store), options: Options());

            Assert.Equal("65", Field(report, "total-participants").Text);
            Assert.Equal("2", Field(report, "program-count").Text);
            Assert.Equal("12,000.50 USD", Field(report, "youth-budget").Text);
            Assert.Empty(report.Findings);
        }

        /// <summary>
        /// Proves a sum over text is a type-mismatch error naming the field and the path, not a wrong number.
        /// </summary>
        [Fact]
        [Trait("finding", FindingCodes.TypeMismatch)]
        public void Map_TypeMismatch_SumOnText_Finding()
        {
            MappedReport report = ReportMapper.Map(
                SumTemplate(),
                Root("{ \"value\": \"many\" }"),
                null,
                Options());

            Assert.Null(Field(report, "total").Text);
            MappingFinding finding = Assert.Single(report.Findings);
            Assert.Equal(FindingCodes.TypeMismatch, finding.Code);
            Assert.Equal(FindingSeverity.Error, finding.severity);
            Assert.Equal("total", finding.FieldId);
            Assert.Equal("value", finding.Path);
        }

        /// <summary>Proves the JSON writes the map date, the section ids, the limit and the severity.</summary>
        [Fact]
        public void ToJson_WritesDateSectionLimitAndSeverity()
        {
            List<TemplateField> fields = new List<TemplateField>
            {
                Field("mission", "Mission", null, "mission", null, true, new Limit(50, LimitUnit.Words)),
                Field("evaluation", "Evaluation", "evaluation.method", null, null, true, null),
            };
            InMemoryAnswerBankStore store = new InMemoryAnswerBankStore();
            store.Save(Answer("mission", "We help young people find work."));

            MappedReport report = ReportMapper.Map(
                Template(fields),
                Root("{}"),
                Bank(store),
                new MappingOptions(
                    new FixedGrantClock(new DateTimeOffset(2026, 12, 10, 0, 0, 0, TimeSpan.Zero)),
                    TimeSpan.FromDays(365),
                    WordCounting.Whitespace));

            using JsonDocument written = JsonDocument.Parse(report.ToJson());

            Assert.StartsWith("2026-12-10", written.RootElement.GetProperty("mappedAt").GetString());
            Assert.Equal("main", written.RootElement.GetProperty("fields")[0].GetProperty("sectionId").GetString());
            Assert.Equal(50, written.RootElement.GetProperty("fields")[0].GetProperty("limit").GetProperty("max").GetInt32());
            Assert.Equal("Error", written.RootElement.GetProperty("findings")[0].GetProperty("severity").GetString());
            Assert.Equal("missing-required", written.RootElement.GetProperty("findings")[0].GetProperty("code").GetString());
        }

        private static Answer Answer(string id, string text)
        {
            return Answer(id, text, new DateTimeOffset(2026, 5, 1, 0, 0, 0, TimeSpan.Zero));
        }

        private static Answer Answer(string id, string text, DateTimeOffset createdAt)
        {
            List<string> tags = new List<string> { "mission" };
            List<AnswerVersion> versions = new List<AnswerVersion>
            {
                new AnswerVersion(1, text, "staff", createdAt, null),
            };
            return new Answer(id, id, tags, versions, 1, false);
        }

        private static AnswerBank Bank(IAnswerBankStore store)
        {
            return new AnswerBank(store, new FixedGrantClock(ClockNow));
        }

        private static ReportTemplate BankTemplate(int limitWords)
        {
            string limit = string.Empty;
            if (limitWords > 0)
            {
                limit = ", \"limit\": { \"max\": "
                    + limitWords.ToString(System.Globalization.CultureInfo.InvariantCulture)
                    + ", \"unit\": \"words\" }";
            }
            string json = "{ \"schemaVersion\": 1, \"id\": \"bank-template\", \"name\": \"Bank template\", \"sections\": ["
                + " { \"id\": \"main\", \"title\": \"Main\", \"fields\": [ { \"id\": \"mission\", \"label\": \"Mission\","
                + " \"type\": \"text\", \"required\": true, \"bankTag\": \"mission\"" + limit + " } ] } ] }";
            return TemplateLoader.FromJson(json);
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

        private static TemplateField Field(
            string id,
            string label,
            string? source,
            string? bankTag,
            string? transform,
            bool required,
            Limit? limit)
        {
            return new TemplateField(id, label, FieldType.Text, required, (source, bankTag, transform), limit);
        }

        private static MappingFinding FindingFor(MappedReport report, string fieldId, string code)
        {
            for (int i = 0; i < report.Findings.Count; i++)
            {
                MappingFinding finding = report.Findings[i];
                if (string.Equals(finding.FieldId, fieldId, StringComparison.Ordinal)
                    && string.Equals(finding.Code, code, StringComparison.Ordinal))
                {
                    return finding;
                }
            }

            throw new InvalidOperationException(
                "The report has no " + code + " finding for '" + fieldId + "'.");
        }

        private static string FixtureTemplate()
        {
            return File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Fixtures", "templates", "mapper-template.json"));
        }

        private static MappedReport MapFixture(string programData, AnswerBank? bank, MappingOptions options)
        {
            using (JsonDocument document = JsonDocument.Parse(programData))
            {
                return ReportMapper.Map(TemplateLoader.FromJson(FixtureTemplate()), document.RootElement, bank, options);
            }
        }

        private static MappedReport MapSourceTemplate(int limitWords, string programData)
        {
            using (JsonDocument document = JsonDocument.Parse(programData))
            {
                return ReportMapper.Map(SourceTemplate(limitWords), document.RootElement, null, Options());
            }
        }

        private static MappingOptions Options()
        {
            return new MappingOptions(new FixedGrantClock(ClockNow), TimeSpan.FromDays(365), WordCounting.Whitespace);
        }

        private static JsonElement Root(string json)
        {
            using (JsonDocument document = JsonDocument.Parse(json))
            {
                return document.RootElement.Clone();
            }
        }

        private static ReportTemplate SingleFieldTemplate(TemplateField field)
        {
            List<TemplateField> fields = new List<TemplateField>();
            fields.Add(field);
            return Template(fields);
        }

        private static ReportTemplate SourceTemplate(int limitWords)
        {
            string json = "{ \"schemaVersion\": 1, \"id\": \"source-template\", \"name\": \"Source template\", \"sections\": ["
                + " { \"id\": \"main\", \"title\": \"Main\", \"fields\": [ { \"id\": \"outcomes\", \"label\": \"Outcomes\","
                + " \"type\": \"text\", \"required\": true, \"source\": \"outcomes\", \"limit\": { \"max\": "
                + limitWords.ToString(System.Globalization.CultureInfo.InvariantCulture)
                + ", \"unit\": \"words\" } } ] } ] }";
            return TemplateLoader.FromJson(json);
        }

        private static ReportTemplate SumTemplate()
        {
            string json = "{ \"schemaVersion\": 1, \"id\": \"sum-template\", \"name\": \"Sum template\", \"sections\": ["
                + " { \"id\": \"main\", \"title\": \"Main\", \"fields\": [ { \"id\": \"total\", \"label\": \"Total\","
                + " \"type\": \"number\", \"required\": true, \"source\": \"value\", \"transform\": \"sum\" } ] } ] }";
            return TemplateLoader.FromJson(json);
        }

        private static ReportTemplate Template(List<TemplateField> fields)
        {
            List<TemplateSection> sections = new List<TemplateSection>();
            sections.Add(new TemplateSection("main", "Main", fields));
            return new ReportTemplate("example", "Example Trust", 1, sections);
        }

        private static string TextOf(MappedReport report, string id)
        {
            MappedField field = Field(report, id);
            if (field.Text == null)
            {
                throw new InvalidOperationException("The report field '" + id + "' has no text.");
            }

            return field.Text;
        }

        private static string Words(int count, string prefix)
        {
            List<string> items = new List<string>(count);
            for (int i = 1; i <= count; i++)
            {
                items.Add(prefix + i.ToString(System.Globalization.CultureInfo.InvariantCulture));
            }

            return string.Join(" ", items);
        }
    }
}
