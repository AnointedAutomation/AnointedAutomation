// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using AnointedAutomation.GrantKit.Bank;
using AnointedAutomation.GrantKit.Mapping;
using AnointedAutomation.GrantKit.Templates;
using Xunit;

namespace AnointedAutomation.GrantKit.Tests
{
    /// <summary>
    /// Tests the mapper: it fills a template from the bank or the program data, applies a transform and a limit, and
    /// reports every missing, mismatched or stale value as a finding.
    /// </summary>
    public sealed class MapperTests
    {
        private const string JsonTemplate =
            "{ \"schemaVersion\": 1, \"id\": \"equivalence\", \"name\": \"Equivalence\", \"sections\": ["
            + " { \"id\": \"org\", \"title\": \"Organization\", \"fields\": ["
            + " { \"id\": \"org-name\", \"label\": \"Name\", \"type\": \"text\", \"required\": true,"
            + " \"source\": \"organization.name\" },"
            + " { \"id\": \"total-served\", \"label\": \"Total served\", \"type\": \"number\", \"required\": true,"
            + " \"source\": \"results.served\", \"transform\": \"sum\" },"
            + " { \"id\": \"mission\", \"label\": \"Mission\", \"type\": \"text\", \"required\": true,"
            + " \"bankTag\": \"mission\" } ] } ] }";

        private const string YamlTemplate =
            "schemaVersion: 1\n"
            + "id: equivalence\n"
            + "name: Equivalence\n"
            + "sections:\n"
            + "  - id: org\n"
            + "    title: Organization\n"
            + "    fields:\n"
            + "      - id: org-name\n"
            + "        label: Name\n"
            + "        type: text\n"
            + "        required: true\n"
            + "        source: organization.name\n"
            + "      - id: total-served\n"
            + "        label: Total served\n"
            + "        type: number\n"
            + "        required: true\n"
            + "        source: results.served\n"
            + "        transform: sum\n"
            + "      - id: mission\n"
            + "        label: Mission\n"
            + "        type: text\n"
            + "        required: true\n"
            + "        bankTag: mission\n";

        /// <summary>Proves a bank tag takes the newest answer among those that carry it, and the version it used.</summary>
        [Fact]
        public void Map_BankTag_TakesTheNewestAnswer()
        {
            InMemoryAnswerBankStore store = new InMemoryAnswerBankStore();
            store.Save(Answer("mission-old", new[] { "mission" }, "Old mission text.", 1, Day(2025, 1, 1)));
            store.Save(Answer("mission-new", new[] { "mission" }, "New mission text.", 2, Day(2026, 3, 1)));

            MappedReport report = Mapper(store).Map(
                Template(BankField("mission", true, "mission")),
                ProgramData.FromJson("{ }"), null);

            MappedField field = Assert.Single(report.Fields);
            Assert.Equal("New mission text.", field.Text);
            Assert.Equal("mission-new", field.AnswerId);
            Assert.Equal(2, field.answerVersion);
            Assert.Empty(report.Findings);
        }

        /// <summary>
        /// Proves date-format writes the ISO date the data holds with the .NET format the transform names, so the
        /// day on the report is the day as written.
        /// </summary>
        /// <param name="transform">The named transform, with its format.</param>
        /// <param name="text">The ISO date text.</param>
        /// <param name="expected">The expected text.</param>
        [Theory]
        [InlineData("date-format:yyyy-MM-dd", "2026-03-01", "2026-03-01")]
        [InlineData("date-format:dd MMMM yyyy", "2026-03-01", "01 March 2026")]
        public void Map_DateFormat_WritesIsoDateWithNamedFormat(string transform, string text, string expected)
        {
            MappedReport report = Mapper(new InMemoryAnswerBankStore()).Map(
                Template(Field("day", true, "value", transform, null)),
                ProgramData.FromJson("{ \"value\": \"" + text + "\" }"), null);

            Assert.Equal(expected, Assert.Single(report.Fields).Text);
            Assert.Empty(report.Findings);
        }

        /// <summary>
        /// Proves a filtered source path with a <c>percent</c> denominator path runs in the mapper: Youth's share
        /// of all participants is 61.5.
        /// </summary>
        [Fact]
        public void Map_FilteredPercent_WritesShareOfAll()
        {
            MappedReport report = Mapper(new InMemoryAnswerBankStore()).Map(
                Template(Field(
                    "share",
                    true,
                    "programs[name=Youth].participants",
                    "percent:programs[*].participants",
                    null)),
                ProgramData.FromJson(
                    "{ \"programs\": [ { \"name\": \"Youth\", \"participants\": 40 },"
                    + " { \"name\": \"Seniors\", \"participants\": 25 } ] }"), null);

            Assert.Equal("61.5", Assert.Single(report.Fields).Text);
            Assert.Empty(report.Findings);
        }

        /// <summary>
        /// Proves the epic rule that one set of program data fills a JSON-defined template and a YAML-defined template
        /// identically: same text, same answer id, same version and same findings.
        /// </summary>
        [Fact]
        public void Map_JsonAndYamlTemplates_SameProgramData_IdenticalReports()
        {
            ProgramData data = ProgramData.FromJson(
                "{ \"organization\": { \"name\": \"Grace Table\" }, \"results\": { \"served\": [120, 310] } }");
            InMemoryAnswerBankStore store = new InMemoryAnswerBankStore();
            store.Save(Answer("mission", new[] { "mission" }, "We feed our neighbors.", 1, Day(2026, 1, 1)));
            ReportMapper mapper = Mapper(store);

            MappedReport fromJson = mapper.Map(TemplateLoader.FromJson(JsonTemplate), data, null);
            MappedReport fromYaml = mapper.Map(TemplateLoader.FromYaml(YamlTemplate), data, null);

            Assert.Equal(3, fromJson.Fields.Count);
            Assert.Equal(fromJson.Fields.Count, fromYaml.Fields.Count);
            for (int i = 0; i < fromJson.Fields.Count; i++)
            {
                Assert.Equal(fromJson.Fields[i].FieldId, fromYaml.Fields[i].FieldId);
                Assert.Equal(fromJson.Fields[i].Text, fromYaml.Fields[i].Text);
                Assert.Equal(fromJson.Fields[i].AnswerId, fromYaml.Fields[i].AnswerId);
                Assert.Equal(fromJson.Fields[i].answerVersion, fromYaml.Fields[i].answerVersion);
            }

            Assert.Empty(fromJson.Findings);
            Assert.Empty(fromYaml.Findings);
            Assert.Equal("Grace Table", fromJson.Fields[0].Text);
            Assert.Equal("430", fromJson.Fields[1].Text);
            Assert.Equal("We feed our neighbors.", fromJson.Fields[2].Text);
            Assert.Equal("mission", fromJson.Fields[2].AnswerId);
            Assert.Equal(1, fromJson.Fields[2].answerVersion);
        }

        /// <summary>
        /// Proves a named transform with an argument runs in the mapper: <c>round:2</c> writes two decimals, half
        /// away from zero, instead of the type-mismatch the older string runner reported for it.
        /// </summary>
        [Fact]
        public void Map_NamedRoundTransform_WritesRoundedText()
        {
            MappedReport report = Mapper(new InMemoryAnswerBankStore()).Map(
                Template(Field("budget", true, "value", "round:2", null)),
                ProgramData.FromJson("{ \"value\": 2.345 }"), null);

            Assert.Equal("2.35", Assert.Single(report.Fields).Text);
            Assert.Empty(report.Findings);
        }

        /// <summary>Proves a null template or a null program data is refused before any work runs.</summary>
        [Fact]
        public void Map_NullInput_Throws()
        {
            ReportMapper mapper = Mapper(new InMemoryAnswerBankStore());
            ProgramData data = ProgramData.FromJson("{ }");

            Assert.Throws<ArgumentNullException>(() => mapper.Map(null!, data, null));
            Assert.Throws<ArgumentNullException>(() => mapper.Map(Template(Field("f", true, "a", null, null)), null!, null));
        }

        /// <summary>Proves an object at a path is not written into a report, and is a type-mismatch finding.</summary>
        [Fact]
        public void Map_ObjectValue_ReportsTypeMismatch()
        {
            MappedReport report = Mapper(new InMemoryAnswerBankStore()).Map(
                Template(Field("organization", true, "organization", null, null)),
                ProgramData.FromJson("{ \"organization\": { \"name\": \"Grace Table\" } }"), null);

            Assert.Null(Assert.Single(report.Fields).Text);
            Assert.Equal(FindingCodes.TypeMismatch, Assert.Single(report.Findings).Code);
        }

        /// <summary>Proves an optional field with no value at its path is null text and a path-not-found finding.</summary>
        [Fact]
        public void Map_OptionalPathMissing_ReportsPathNotFound()
        {
            MappedReport report = Mapper(new InMemoryAnswerBankStore()).Map(
                Template(Field("outcomes", false, "results.outcomes", null, null)),
                ProgramData.FromJson("{ \"results\": { } }"), null);

            Assert.Null(Assert.Single(report.Fields).Text);
            MappingFinding finding = Assert.Single(report.Findings);
            Assert.Equal(FindingCodes.PathNotFound, finding.Code);
            Assert.Equal(FindingSeverity.Warning, finding.severity);
            Assert.Equal("results.outcomes", finding.Path);
        }

        /// <summary>Proves an over-limit value keeps its text and adds a warning that names the count and the limit.</summary>
        [Fact]
        public void Map_OverLimit_ReportsOverLimitWithCount()
        {
            Limit limit = new Limit(3, LimitUnit.Words);

            MappedReport report = Mapper(new InMemoryAnswerBankStore()).Map(
                Template(Field("mission", true, "mission", null, limit)),
                ProgramData.FromJson("{ \"mission\": \"We feed hungry neighbors every Saturday\" }"), null);

            Assert.Equal("We feed hungry neighbors every Saturday", Assert.Single(report.Fields).Text);
            MappingFinding finding = Assert.Single(report.Findings);
            Assert.Equal(FindingCodes.OverLimit, finding.Code);
            Assert.Contains("6 words", finding.Message, StringComparison.Ordinal);
            Assert.Contains("limit of 3 words", finding.Message, StringComparison.Ordinal);
        }

        /// <summary>
        /// Proves a percent past the decimal range is a type-mismatch finding, not an exception, since the exponent
        /// notation makes a value like 1e27 easy to reach.
        /// </summary>
        [Fact]
        public void Map_PercentPastDecimalRange_ReportsTypeMismatch()
        {
            MappedReport report = Mapper(new InMemoryAnswerBankStore()).Map(
                Template(Field("share", true, "value", "percent:total", null)),
                ProgramData.FromJson("{ \"value\": 1e27, \"total\": 1 }"), null);

            Assert.Null(Assert.Single(report.Fields).Text);
            MappingFinding finding = Assert.Single(report.Findings);
            Assert.Equal(FindingCodes.TypeMismatch, finding.Code);
            Assert.Equal("value", finding.Path);
        }

        /// <summary>Proves a required field with no value is an error finding, and the report still lists every field.</summary>
        [Fact]
        public void Map_RequiredPathMissing_ReportsMissingRequired()
        {
            MappedReport report = Mapper(new InMemoryAnswerBankStore()).Map(
                Template(Field("evaluation", true, "results.evaluation", null, null)),
                ProgramData.FromJson("{ \"results\": { } }"), null);

            Assert.Single(report.Fields);
            MappingFinding finding = Assert.Single(report.Findings);
            Assert.Equal(FindingCodes.MissingRequired, finding.Code);
            Assert.Equal(FindingSeverity.Error, finding.severity);
            Assert.Equal("evaluation", finding.FieldId);
        }

        /// <summary>Proves the report lists every field in template order, across sections.</summary>
        [Fact]
        public void Map_ResultFields_FollowTemplateOrder()
        {
            List<TemplateField> first = new List<TemplateField>
            {
                Field("one", true, "a", null, null),
                Field("two", true, "b", null, null),
            };
            List<TemplateField> second = new List<TemplateField>
            {
                Field("three", true, "c", null, null),
            };
            List<TemplateSection> sections = new List<TemplateSection>
            {
                new TemplateSection("first", "First", first),
                new TemplateSection("second", "Second", second),
            };
            ReportTemplate template = new ReportTemplate("ordered", "Ordered", 1, sections);

            MappedReport report = Mapper(new InMemoryAnswerBankStore()).Map(
                template,
                ProgramData.FromJson("{ \"c\": \"3\", \"a\": \"1\", \"b\": \"2\" }"), null);

            Assert.Equal("one", report.Fields[0].FieldId);
            Assert.Equal("two", report.Fields[1].FieldId);
            Assert.Equal("three", report.Fields[2].FieldId);
        }

        /// <summary>Proves a retired answer never fills a field, so a required field with only a retired answer fails.</summary>
        [Fact]
        public void Map_RetiredAnswer_IsIgnored()
        {
            InMemoryAnswerBankStore store = new InMemoryAnswerBankStore();
            store.Save(RetiredAnswer("mission-old", new[] { "mission" }, "Old mission text."));

            MappedReport report = Mapper(store).Map(
                Template(BankField("mission", true, "mission")),
                ProgramData.FromJson("{ }"), null);

            Assert.Null(Assert.Single(report.Fields).Text);
            Assert.Equal(FindingCodes.MissingRequired, Assert.Single(report.Findings).Code);
        }

        /// <summary>Proves filter and [*] source paths resolve without a transform in the profile-capable mapper too.</summary>
        [Fact]
        public void Map_SelectorPathsWithoutTransform_ResolveFixtureValues()
        {
            List<TemplateField> fields = new List<TemplateField>
            {
                Field("program-names", true, "programs[*].name", null, null),
                Field("youth-participants", true, "programs[name=Youth].participants", null, null),
            };
            List<TemplateSection> sections = new List<TemplateSection>
            {
                new TemplateSection("main", "Main", fields),
            };
            ReportTemplate template = new ReportTemplate("selector-template", "Selector template", 1, sections);

            MappedReport report = Mapper(new InMemoryAnswerBankStore()).Map(
                template,
                ProgramData.FromJson(Fixtures.ProgramData()),
                null);

            Assert.Equal("Youth, Seniors", report.Fields[0].Text);
            Assert.Equal("40", report.Fields[1].Text);
            Assert.Empty(report.Findings);
        }

        /// <summary>Proves a sequence without a transform is written as its items joined by a comma and a space.</summary>
        [Fact]
        public void Map_SequenceWithoutTransform_JoinsWithCommaSpace()
        {
            MappedReport report = Mapper(new InMemoryAnswerBankStore()).Map(
                Template(Field("programs", true, "programs", null, null)),
                ProgramData.FromJson("{ \"programs\": [\"pantry\", \"tutoring\"] }"), null);

            Assert.Equal("pantry, tutoring", Assert.Single(report.Fields).Text);
        }

        /// <summary>Proves a text field takes the scalar at its source path unchanged.</summary>
        [Fact]
        public void Map_SourcePath_FillsTextField()
        {
            MappedReport report = Mapper(new InMemoryAnswerBankStore()).Map(
                Template(Field("greeting", true, "organization.greeting", null, null)),
                ProgramData.FromJson("{ \"organization\": { \"greeting\": \"Grace and peace\" } }"), null);

            Assert.Equal("Grace and peace", Assert.Single(report.Fields).Text);
            Assert.Empty(report.Findings);
        }

        /// <summary>Proves an answer older than the window still fills the field and adds a stale-answer warning.</summary>
        [Fact]
        public void Map_StaleAnswer_ReportsStaleAnswer()
        {
            InMemoryAnswerBankStore store = new InMemoryAnswerBankStore();
            store.Save(Answer("mission", new[] { "mission" }, "We serve.", 1, Day(2020, 1, 1)));

            MappedReport report = Mapper(store).Map(
                Template(BankField("mission", true, "mission")),
                ProgramData.FromJson("{ }"), null);

            Assert.Equal("We serve.", Assert.Single(report.Fields).Text);
            MappingFinding finding = Assert.Single(report.Findings);
            Assert.Equal(FindingCodes.StaleAnswer, finding.Code);
            Assert.Equal(FindingSeverity.Warning, finding.severity);
        }

        /// <summary>
        /// Proves a <c>[*]</c> source path resolves every match in the mapper, so <c>sum</c> adds both programs.
        /// </summary>
        [Fact]
        public void Map_StarPathSum_SumsEveryMatch()
        {
            MappedReport report = Mapper(new InMemoryAnswerBankStore()).Map(
                Template(Field("total", true, "programs[*].participants", "sum", null)),
                ProgramData.FromJson(
                    "{ \"programs\": [ { \"participants\": 40 }, { \"participants\": 25 } ] }"), null);

            Assert.Equal("65", Assert.Single(report.Fields).Text);
            Assert.Empty(report.Findings);
        }

        /// <summary>Proves a transform that cannot run on the value is a type-mismatch finding, not a wrong number.</summary>
        [Fact]
        public void Map_TransformOnText_ReportsTypeMismatch()
        {
            MappedReport report = Mapper(new InMemoryAnswerBankStore()).Map(
                Template(Field("total", true, "value", "sum", null)),
                ProgramData.FromJson("{ \"value\": \"many\" }"), null);

            Assert.Null(Assert.Single(report.Fields).Text);
            MappingFinding finding = Assert.Single(report.Findings);
            Assert.Equal(FindingCodes.TypeMismatch, finding.Code);
            Assert.Equal("value", finding.Path);
        }

        /// <summary>
        /// Proves a total past the decimal range is a type-mismatch finding, not an exception, so one run still
        /// reports everything that must be fixed.
        /// </summary>
        /// <param name="transform">The transform name.</param>
        [Theory]
        [InlineData("sum")]
        [InlineData("average")]
        public void Map_TransformPastDecimalRange_ReportsTypeMismatch(string transform)
        {
            MappedReport report = Mapper(new InMemoryAnswerBankStore()).Map(
                Template(Field("total", true, "value", transform, null)),
                ProgramData.FromJson("{ \"value\": [5e28, 5e28] }"), null);

            Assert.Null(Assert.Single(report.Fields).Text);
            MappingFinding finding = Assert.Single(report.Findings);
            Assert.Equal(FindingCodes.TypeMismatch, finding.Code);
            Assert.Equal("value", finding.Path);
        }

        /// <summary>Proves each transform writes invariant text from the value at the field's path.</summary>
        /// <param name="transform">The transform name.</param>
        /// <param name="json">The program data JSON.</param>
        /// <param name="expected">The expected text.</param>
        [Theory]
        [InlineData("sum", "{ \"value\": [120, 310] }", "430")]
        [InlineData("count", "{ \"value\": [\"a\", \"b\", \"c\"] }", "3")]
        [InlineData("average", "{ \"value\": [2, 4] }", "3")]
        [InlineData("percent:total", "{ \"value\": 12.5, \"total\": 100 }", "12.5")]
        [InlineData("join:, ", "{ \"value\": [\"alpha\", \"beta\"] }", "alpha, beta")]
        [InlineData("date-format:yyyy-MM-dd", "{ \"value\": \"2026-12-09\" }", "2026-12-09")]
        [InlineData("round:0", "{ \"value\": 2.5 }", "3")]
        [InlineData("currency:USD", "{ \"value\": 1234.5 }", "1,234.50 USD")]
        [InlineData("sum", "{ \"value\": [1.5e3, 250] }", "1750")]
        [InlineData("average", "{ \"value\": [1.5e3, 500] }", "1000")]
        [InlineData("percent:total", "{ \"value\": 1.5e2, \"total\": 1 }", "15000.0")]
        [InlineData("round:0", "{ \"value\": 1.5e3 }", "1500")]
        [InlineData("currency:USD", "{ \"value\": 1.5e3 }", "1,500.00 USD")]
        public void Map_Transform_WritesInvariantText(string transform, string json, string expected)
        {
            MappedReport report = Mapper(new InMemoryAnswerBankStore()).Map(
                Template(Field("value-field", true, "value", transform, null)),
                ProgramData.FromJson(json), null);

            Assert.Equal(expected, Assert.Single(report.Fields).Text);
            Assert.Empty(report.Findings);
        }

        /// <summary>Proves a mapper with a null dependency or a stale window below one day fails at construction.</summary>
        [Fact]
        public void ReportMapper_InvalidArguments_Throws()
        {
            IGrantClock clock = new FixedGrantClock(Day(2026, 6, 1));

            Assert.Throws<ArgumentNullException>(() => new ReportMapper(null!, clock, 365));
            Assert.Throws<ArgumentNullException>(() => new ReportMapper(new InMemoryAnswerBankStore(), null!, 365));
            Assert.Throws<ArgumentException>(
                () => new ReportMapper(new InMemoryAnswerBankStore(), clock, 0));
        }

        private static Answer Answer(
            string id,
            IReadOnlyList<string> tags,
            string text,
            int version,
            DateTimeOffset createdAt)
        {
            List<AnswerVersion> versions = new List<AnswerVersion>();
            for (int i = 1; i <= version; i++)
            {
                string itemText = i == version ? text : "Earlier text " + i + ".";
                versions.Add(new AnswerVersion(i, itemText, "staff", createdAt.AddDays(i - 1), null));
            }

            return new Answer(id, id, tags, versions, version, false);
        }

        private static TemplateField BankField(string id, bool required, string tag)
        {
            return new TemplateField(id, id, FieldType.Text, required, (null, tag, null), null);
        }

        private static DateTimeOffset Day(int year, int month, int day)
        {
            return new DateTimeOffset(year, month, day, 0, 0, 0, TimeSpan.Zero);
        }

        private static TemplateField Field(
            string id,
            bool required,
            string source,
            string? transform,
            Limit? limit)
        {
            return new TemplateField(id, id, FieldType.Text, required, (source, null, transform), limit);
        }

        private static ReportMapper Mapper(IAnswerBankStore store)
        {
            return new ReportMapper(store, new FixedGrantClock(Day(2026, 6, 1)), 365);
        }

        private static Answer RetiredAnswer(string id, IReadOnlyList<string> tags, string text)
        {
            List<AnswerVersion> versions = new List<AnswerVersion>
            {
                new AnswerVersion(1, text, "staff", Day(2026, 1, 1), null),
            };
            return new Answer(id, id, tags, versions, 1, true);
        }

        private static ReportTemplate Template(TemplateField field)
        {
            List<TemplateField> fields = new List<TemplateField> { field };
            List<TemplateSection> sections = new List<TemplateSection>
            {
                new TemplateSection("main", "Main", fields),
            };
            return new ReportTemplate("test-template", "Test template", 1, sections);
        }
    }
}
