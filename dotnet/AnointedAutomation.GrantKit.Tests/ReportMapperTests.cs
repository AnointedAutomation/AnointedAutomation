// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Text.Json;
using AnointedAutomation.GrantKit.Bank;
using AnointedAutomation.GrantKit.Mapping;
using AnointedAutomation.GrantKit.Templates;
using Xunit;

namespace AnointedAutomation.GrantKit.Tests
{
    /// <summary>Covers #922: the mapper fills a funder template from program data and the bank, and reports every
    /// finding the acceptance criteria name.</summary>
    public class ReportMapperTests
    {
        /// <summary>Proves a fixture with two programs fills a template, and its sums, counts, average, join, date and
        /// currency match the values worked out by hand.</summary>
        [Fact]
        public void Map_TwoPrograms_FillsSumsAndCounts()
        {
            using JsonDocument data = JsonDocument.Parse(ProgramDataJson());
            MappedReport report = ReportMapper.Map(
                TwoProgramTemplate(),
                data.RootElement,
                BankWithMission(),
                new MappingOptions(FixedClock()));

            Assert.Equal("Example Community Trust", Field(report, "org-name").Text);
            Assert.Equal("120", Field(report, "youth-participants").Text);
            Assert.Equal("3", Field(report, "youth-months").Text);
            Assert.Equal("40", Field(report, "youth-average").Text);
            Assert.Equal("80", Field(report, "seniors-participants").Text);
            Assert.Equal("40 found work and 60 finished school", Field(report, "youth-outcomes").Text);
            Assert.Equal("15/01/2026", Field(report, "youth-start").Text);
            Assert.Equal("4,000.00 USD", Field(report, "youth-venue").Text);
        }

        /// <summary>Proves a missing required path names the field and its path, and the rest of the report still fills.</summary>
        [Fact]
        public void Map_MissingRequired_NamesFieldAndPath()
        {
            List<ReportField> fields = new List<ReportField>
            {
                new ReportField("org-name", "Name", "organization.address", null, null, null, true, 0, LimitUnit.None),
                new ReportField("youth-participants", "Youth participants", "programs[name=Youth].monthlyParticipants", null, "sum", null, true, 0, LimitUnit.None)
            };
            using JsonDocument data = JsonDocument.Parse(ProgramDataJson());

            MappedReport report = ReportMapper.Map(
                new ReportTemplate("example", "Example Trust", fields),
                data.RootElement,
                null,
                new MappingOptions(FixedClock()));

            Finding finding = FindingFor(report, "org-name", FindingCode.MissingRequired);
            Assert.Equal("organization.address", finding.Path);
            Assert.Contains("org-name", finding.Message);
            Assert.Equal(string.Empty, Field(report, "org-name").Text);
            Assert.Equal("120", Field(report, "youth-participants").Text);
            Assert.Equal(2, report.Fields.Count);
        }

        /// <summary>Proves an optional path with no value is a path-not-found finding, not a missing required one.</summary>
        [Fact]
        public void Map_OptionalMissing_PathNotFound()
        {
            List<ReportField> fields = new List<ReportField>
            {
                new ReportField("city", "City", "organization.city", null, null, null, false, 0, LimitUnit.None)
            };
            using JsonDocument data = JsonDocument.Parse(ProgramDataJson());

            MappedReport report = ReportMapper.Map(
                new ReportTemplate("example", "Example Trust", fields),
                data.RootElement,
                null,
                new MappingOptions(FixedClock()));

            Assert.Equal(FindingCode.PathNotFound, report.Findings[0].code);
            Assert.Equal("organization.city", report.Findings[0].Path);
        }

        /// <summary>Proves a value that is not a text value is a type-mismatch finding, and the field stays empty.</summary>
        [Fact]
        public void Map_ArrayWithoutTransform_TypeMismatch()
        {
            List<ReportField> fields = new List<ReportField>
            {
                new ReportField("programs", "Programs", "programs", null, null, null, true, 0, LimitUnit.None)
            };
            using JsonDocument data = JsonDocument.Parse(ProgramDataJson());

            MappedReport report = ReportMapper.Map(
                new ReportTemplate("example", "Example Trust", fields),
                data.RootElement,
                null,
                new MappingOptions(FixedClock()));

            Finding finding = FindingFor(report, "programs", FindingCode.TypeMismatch);
            Assert.Contains("an array", finding.Message);
            Assert.Equal(string.Empty, Field(report, "programs").Text);
        }

        /// <summary>Proves a transform that cannot read its value is a type-mismatch finding.</summary>
        [Fact]
        public void Map_TransformCannotRead_TypeMismatch()
        {
            List<ReportField> fields = new List<ReportField>
            {
                new ReportField("name-sum", "Name sum", "organization.name", null, "sum", null, false, 0, LimitUnit.None)
            };
            using JsonDocument data = JsonDocument.Parse(ProgramDataJson());

            MappedReport report = ReportMapper.Map(
                new ReportTemplate("example", "Example Trust", fields),
                data.RootElement,
                null,
                new MappingOptions(FixedClock()));

            Finding finding = FindingFor(report, "name-sum", FindingCode.TypeMismatch);
            Assert.Contains("sum", finding.Message);
        }

        /// <summary>Proves an over-limit bank answer is trimmed to the field limit and the finding lists the removed text.</summary>
        [Fact]
        public void Map_OverLimit_TrimsAnswerAndListsRemovedText()
        {
            using JsonDocument data = JsonDocument.Parse(ProgramDataJson());
            MappedReport report = ReportMapper.Map(
                TwoProgramTemplate(),
                data.RootElement,
                BankWithMission(),
                new MappingOptions(FixedClock()));

            MappedField mission = Field(report, "mission");
            Finding finding = FindingFor(report, "mission", FindingCode.OverLimit);

            Assert.Equal("We help young people in", mission.Text);
            Assert.Equal("need of work.", finding.RemovedText);
            Assert.Contains("8 words", finding.Message);
        }

        /// <summary>Proves a bank field records the version of the answer it used, so a team knows which wording went out.</summary>
        [Fact]
        public void Map_BankField_RecordsAnswerVersion()
        {
            using JsonDocument data = JsonDocument.Parse(ProgramDataJson());
            MappedReport report = ReportMapper.Map(
                TwoProgramTemplate(),
                data.RootElement,
                BankWithMission(),
                new MappingOptions(FixedClock()));

            Assert.Equal(1, Field(report, "mission").answerVersion);
            Assert.Null(Field(report, "org-name").answerVersion);
        }

        /// <summary>Proves a required tag with no answer in the bank is a missing-required finding that names the tag.</summary>
        [Fact]
        public void Map_TagWithoutAnswer_MissingRequired()
        {
            InMemoryAnswerBankStore store = new InMemoryAnswerBankStore();
            AnswerBank bank = new AnswerBank(store, FixedClock());
            bank.Add("need", "Need statement", new List<string> { "need" }, "The need is clear.", "AF", null);
            using JsonDocument data = JsonDocument.Parse(ProgramDataJson());

            MappedReport report = ReportMapper.Map(
                TwoProgramTemplate(),
                data.RootElement,
                bank,
                new MappingOptions(FixedClock()));

            Finding finding = FindingFor(report, "mission", FindingCode.MissingRequired);
            Assert.Equal("tag:mission", finding.Path);
            Assert.Contains("mission", finding.Message);
        }

        /// <summary>Proves an optional tag with no bank at all is a path-not-found finding, so a map runs without a bank.</summary>
        [Fact]
        public void Map_NoBank_OptionalTag_PathNotFound()
        {
            List<ReportField> fields = new List<ReportField>
            {
                new ReportField("mission", "Mission", null, "mission", null, null, false, 0, LimitUnit.None)
            };
            using JsonDocument data = JsonDocument.Parse(ProgramDataJson());

            MappedReport report = ReportMapper.Map(
                new ReportTemplate("example", "Example Trust", fields),
                data.RootElement,
                null,
                new MappingOptions(FixedClock()));

            Assert.Equal(FindingCode.PathNotFound, report.Findings[0].code);
            Assert.Equal("tag:mission", report.Findings[0].Path);
        }

        /// <summary>Proves an answer older than the configured age is a stale-answer finding, and the field still fills.</summary>
        [Fact]
        public void Map_StaleAnswer_Reported()
        {
            using JsonDocument data = JsonDocument.Parse(ProgramDataJson());
            MappedReport report = ReportMapper.Map(
                TwoProgramTemplate(),
                data.RootElement,
                BankWithMission(),
                new MappingOptions(FixedClock(), TimeSpan.FromDays(30)));

            Finding stale = FindingFor(report, "mission", FindingCode.StaleAnswer);

            Assert.Contains("2026-01-01", stale.Message);
            Assert.Contains("30 days", stale.Message);
            Assert.False(string.IsNullOrEmpty(Field(report, "mission").Text));
        }

        /// <summary>Proves a fresh answer raises no stale-answer finding.</summary>
        [Fact]
        public void Map_FreshAnswer_NotStale()
        {
            InMemoryAnswerBankStore store = new InMemoryAnswerBankStore();
            AnswerBank bank = new AnswerBank(
                store,
                new FixedGrantClock(new DateTimeOffset(2026, 12, 1, 0, 0, 0, TimeSpan.Zero)));
            bank.Add("mission", "Mission statement", new List<string> { "mission" }, "We help young people.", "AF", null);
            using JsonDocument data = JsonDocument.Parse(ProgramDataJson());

            MappedReport report = ReportMapper.Map(
                TwoProgramTemplate(),
                data.RootElement,
                bank,
                new MappingOptions(FixedClock(), TimeSpan.FromDays(30)));

            for (int i = 0; i < report.Findings.Count; i++)
            {
                Assert.NotEqual(FindingCode.StaleAnswer, report.Findings[i].code);
            }
        }

        /// <summary>Proves a retired answer is never used, so a retired wording cannot reach a funder.</summary>
        [Fact]
        public void Map_RetiredAnswer_NotUsed()
        {
            AnswerBank bank = BankWithMission();
            bank.Retire("mission");
            using JsonDocument data = JsonDocument.Parse(ProgramDataJson());

            MappedReport report = ReportMapper.Map(
                TwoProgramTemplate(),
                data.RootElement,
                bank,
                new MappingOptions(FixedClock()));

            Finding finding = FindingFor(report, "mission", FindingCode.MissingRequired);
            Assert.Contains("tag:mission", finding.Path);
        }

        /// <summary>Proves the same inputs and the same clock give byte-identical JSON, so two runs can be compared.</summary>
        [Fact]
        public void Map_SameInputs_SameJson()
        {
            using JsonDocument data = JsonDocument.Parse(ProgramDataJson());

            MappedReport first = ReportMapper.Map(
                TwoProgramTemplate(),
                data.RootElement,
                BankWithMission(),
                new MappingOptions(FixedClock()));
            MappedReport second = ReportMapper.Map(
                TwoProgramTemplate(),
                data.RootElement,
                BankWithMission(),
                new MappingOptions(FixedClock()));

            Assert.Equal(first.ToJson(), second.ToJson());
        }

        /// <summary>Proves the report writes each field in form order, whatever the program data holds.</summary>
        [Fact]
        public void Map_FieldsInFormOrder()
        {
            using JsonDocument data = JsonDocument.Parse(ProgramDataJson());
            MappedReport report = ReportMapper.Map(
                TwoProgramTemplate(),
                data.RootElement,
                BankWithMission(),
                new MappingOptions(FixedClock()));

            Assert.Equal("org-name", report.Fields[0].Id);
            Assert.Equal("mission", report.Fields[report.Fields.Count - 1].Id);
        }

        /// <summary>Proves the JSON names each finding with its dashed code, so a reader can tell a missing value from
        /// a trimmed one.</summary>
        [Fact]
        public void ToJson_NamesFindingsByCode()
        {
            using JsonDocument data = JsonDocument.Parse(ProgramDataJson());
            MappedReport report = ReportMapper.Map(
                TwoProgramTemplate(),
                data.RootElement,
                BankWithMission(),
                new MappingOptions(FixedClock()));

            using JsonDocument written = JsonDocument.Parse(report.ToJson());

            Assert.Equal("example", written.RootElement.GetProperty("templateId").GetString());
            Assert.Equal("over-limit", written.RootElement.GetProperty("findings")[0].GetProperty("code").GetString());
            Assert.Equal("need of work.", written.RootElement.GetProperty("findings")[0].GetProperty("removedText").GetString());
            Assert.Equal(1, written.RootElement.GetProperty("fields")[report.Fields.Count - 1].GetProperty("answerVersion").GetInt32());
        }

        /// <summary>Proves a program data value that is not an object is refused, because a path needs names to read.</summary>
        [Fact]
        public void Map_NonObjectProgramData_Throws()
        {
            using JsonDocument data = JsonDocument.Parse("[1, 2]");

            Assert.Throws<ArgumentException>(
                () => ReportMapper.Map(TwoProgramTemplate(), data.RootElement, null, new MappingOptions(FixedClock())));
        }

        /// <summary>Proves a null template is refused, so a map always has fields to fill.</summary>
        [Fact]
        public void Map_NullTemplate_Throws()
        {
            using JsonDocument data = JsonDocument.Parse(ProgramDataJson());

            Assert.Throws<ArgumentNullException>(
                () => ReportMapper.Map(null!, data.RootElement, null, new MappingOptions(FixedClock())));
        }

        /// <summary>Proves null options are refused, because the clock is part of the result.</summary>
        [Fact]
        public void Map_NullOptions_Throws()
        {
            using JsonDocument data = JsonDocument.Parse(ProgramDataJson());

            Assert.Throws<ArgumentNullException>(
                () => ReportMapper.Map(TwoProgramTemplate(), data.RootElement, null, null!));
        }

        /// <summary>Proves a map with no findings reports itself complete.</summary>
        [Fact]
        public void Map_NoFindings_IsComplete()
        {
            List<ReportField> fields = new List<ReportField>
            {
                new ReportField("org-name", "Name", "organization.name", null, null, null, true, 0, LimitUnit.None)
            };
            using JsonDocument data = JsonDocument.Parse(ProgramDataJson());

            MappedReport report = ReportMapper.Map(
                new ReportTemplate("example", "Example Trust", fields),
                data.RootElement,
                null,
                new MappingOptions(FixedClock()));

            Assert.True(report.IsComplete);
            Assert.Empty(report.Findings);
        }

        private static ReportField MissionField()
        {
            return new ReportField("mission", "Mission statement", null, "mission", null, null, true, 5, LimitUnit.Words);
        }

        private static ReportTemplate TwoProgramTemplate()
        {
            List<ReportField> fields = new List<ReportField>
            {
                new ReportField("org-name", "Organization name", "organization.name", null, null, null, true, 0, LimitUnit.None),
                new ReportField("youth-participants", "Youth participants served", "programs[name=Youth].monthlyParticipants", null, "sum", null, true, 0, LimitUnit.None),
                new ReportField("youth-months", "Youth months reported", "programs[name=Youth].monthlyParticipants", null, "count", null, true, 0, LimitUnit.None),
                new ReportField("youth-average", "Youth participants per month", "programs[name=Youth].monthlyParticipants", null, "average", null, false, 0, LimitUnit.None),
                new ReportField("seniors-participants", "Senior participants served", "programs[name=Seniors].monthlyParticipants", null, "sum", null, true, 0, LimitUnit.None),
                new ReportField("youth-outcomes", "Youth outcomes", "programs[name=Youth].outcomes", null, "join", " and ", false, 0, LimitUnit.None),
                new ReportField("youth-start", "Youth program start", "programs[name=Youth].startDate", null, "date-format", "dd/MM/yyyy", false, 0, LimitUnit.None),
                new ReportField("youth-venue", "Youth venue budget", "programs[name=Youth].budget.lines[1].amount", null, "currency", "USD", false, 0, LimitUnit.None),
                MissionField()
            };
            return new ReportTemplate("example", "Example Trust general fund", fields);
        }

        private static AnswerBank BankWithMission()
        {
            AnswerBank bank = new AnswerBank(
                new InMemoryAnswerBankStore(),
                new FixedGrantClock(new DateTimeOffset(2026, 1, 1, 0, 0, 0, TimeSpan.Zero)));
            bank.Add(
                "mission",
                "Mission statement",
                new List<string> { "mission" },
                "We help young people in need of work.",
                "AF",
                null);
            return bank;
        }

        private static FixedGrantClock FixedClock()
        {
            return new FixedGrantClock(new DateTimeOffset(2026, 12, 10, 0, 0, 0, TimeSpan.Zero));
        }

        private static MappedField Field(MappedReport report, string id)
        {
            for (int i = 0; i < report.Fields.Count; i++)
            {
                if (string.Equals(report.Fields[i].Id, id, StringComparison.Ordinal))
                {
                    return report.Fields[i];
                }
            }
            throw new InvalidOperationException("The report has no field '" + id + "'.");
        }

        private static Finding FindingFor(MappedReport report, string fieldId, FindingCode code)
        {
            for (int i = 0; i < report.Findings.Count; i++)
            {
                Finding finding = report.Findings[i];
                if (string.Equals(finding.FieldId, fieldId, StringComparison.Ordinal) && finding.code == code)
                {
                    return finding;
                }
            }
            throw new InvalidOperationException(
                "The report has no " + Finding.WireName(code) + " finding for '" + fieldId + "'.");
        }

        private static string ProgramDataJson()
        {
            return """
                {
                  "organization": { "name": "Example Community Trust" },
                  "programs": [
                    {
                      "name": "Youth",
                      "monthlyParticipants": [30, 40, 50],
                      "outcomes": ["40 found work", "60 finished school"],
                      "budget": { "lines": [ { "label": "Staff", "amount": 25000.50 }, { "label": "Venue", "amount": 4000 } ] },
                      "startDate": "2026-01-15T00:00:00Z"
                    },
                    {
                      "name": "Seniors",
                      "monthlyParticipants": [20, 25, 35],
                      "outcomes": ["55 stayed connected"],
                      "budget": { "lines": [ { "label": "Transport", "amount": 7500 } ] },
                      "startDate": "2026-02-01T00:00:00Z"
                    }
                  ]
                }
                """;
        }
    }
}
