// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Globalization;
using AnointedAutomation.GrantKit.Bank;
using AnointedAutomation.GrantKit.Mapping;
using AnointedAutomation.GrantKit.Templates;
using AnointedAutomation.GrantKit.Trimming;
using Xunit;

namespace AnointedAutomation.GrantKit.Tests
{
    public sealed class ModelTests
    {
        private static readonly DateTimeOffset Written =
            new DateTimeOffset(2026, 1, 2, 3, 4, 5, TimeSpan.Zero);

        /// <summary>An id with a space is rejected, and the message is exactly the text #872 fixes.</summary>
        [Fact]
        public void Answer_InvalidId_Throws()
        {
            ArgumentException error = Assert.Throws<ArgumentException>(() => new Answer(
                "Bad Id",
                "Mission",
                new List<string>(),
                new List<AnswerVersion> { Version(1, "We serve.") },
                1,
                false));

            Assert.Equal(
                "Answer id 'Bad Id' must match ^[a-z0-9][a-z0-9-]{0,63}$.",
                error.Message);
        }

        /// <summary>An id with a trailing newline is rejected, so a line break cannot reach the bank or the JSON.</summary>
        [Fact]
        public void Answer_IdWithTrailingNewline_Throws()
        {
            Assert.Throws<ArgumentException>(() => new Answer(
                "abc\n",
                "Mission",
                new List<string>(),
                new List<AnswerVersion> { Version(1, "We serve.") },
                1,
                false));
        }

        /// <summary>Versions that skip a number are rejected, so the history cannot have a gap.</summary>
        [Fact]
        public void Answer_VersionGap_Throws()
        {
            Assert.Throws<ArgumentException>(() => new Answer(
                "mission",
                "Mission",
                new List<string>(),
                new List<AnswerVersion> { Version(1, "We serve."), Version(3, "We serve still.") },
                1,
                false));
        }

        /// <summary>Tags are stored lower-case, distinct and sorted in ordinal order.</summary>
        [Fact]
        public void Answer_Tags_NormalizedSortedDistinct()
        {
            Answer answer = new Answer(
                "mission",
                "Mission",
                new List<string> { "Mission", "mission", "Board" },
                new List<AnswerVersion> { Version(1, "We serve.") },
                1,
                false);

            Assert.Equal(2, answer.Tags.Count);
            Assert.Equal("board", answer.Tags[0]);
            Assert.Equal("mission", answer.Tags[1]);
        }

        /// <summary>A limit of zero words is invalid.</summary>
        [Fact]
        public void Limit_ZeroMax_Throws()
        {
            Assert.Throws<ArgumentException>(() => new Limit(0, LimitUnit.Words));
        }

        /// <summary>A negative limit is invalid.</summary>
        [Fact]
        public void Limit_NegativeMax_Throws()
        {
            Assert.Throws<ArgumentException>(() => new Limit(-1, LimitUnit.Characters));
        }

        /// <summary>A field filled from both a source path and a bank tag is rejected.</summary>
        [Fact]
        public void TemplateField_BothSourceAndTag_Throws()
        {
            Assert.Throws<ArgumentException>(() => new TemplateField(
                "org-name",
                "Organization name",
                FieldType.Text,
                true,
                "organization.name",
                "mission",
                null,
                null));
        }

        /// <summary>A field filled from neither a source path nor a bank tag is rejected.</summary>
        [Fact]
        public void TemplateField_NeitherSourceNorTag_Throws()
        {
            Assert.Throws<ArgumentException>(() => new TemplateField(
                "org-name",
                "Organization name",
                FieldType.Text,
                true,
                null,
                null,
                null,
                null));
        }

        /// <summary>A transform without a source path is rejected, because there is nothing to transform.</summary>
        [Fact]
        public void TemplateField_TransformWithoutSource_Throws()
        {
            Assert.Throws<ArgumentException>(() => new TemplateField(
                "org-name",
                "Organization name",
                FieldType.Text,
                true,
                null,
                "mission",
                "upper",
                null));
        }

        /// <summary>One field id in two sections is rejected, and the message names the id.</summary>
        [Fact]
        public void ReportTemplate_DuplicateFieldIdAcrossSections_Throws()
        {
            TemplateSection first = new TemplateSection(
                "summary",
                "Summary",
                new List<TemplateField> { TaggedField("org-name", "mission") });
            TemplateSection second = new TemplateSection(
                "detail",
                "Detail",
                new List<TemplateField> { TaggedField("org-name", "mission") });

            ArgumentException error = Assert.Throws<ArgumentException>(() => new ReportTemplate(
                "annual",
                "Annual report",
                1,
                new List<TemplateSection> { first, second }));

            Assert.Contains("org-name", error.Message, StringComparison.Ordinal);
        }

        /// <summary>A template with a schema version other than 1 is rejected.</summary>
        [Fact]
        public void ReportTemplate_WrongSchemaVersion_Throws()
        {
            Assert.Throws<ArgumentException>(() => new ReportTemplate(
                "annual",
                "Annual report",
                2,
                new List<TemplateSection>
                {
                    new TemplateSection("summary", "Summary", new List<TemplateField> { TaggedField("org-name", "mission") }),
                }));
        }

        /// <summary>The template id message is exactly the text #872 fixes, without the regex anchor used to match.</summary>
        [Fact]
        public void ReportTemplate_InvalidId_MessageExact()
        {
            ArgumentException error = Assert.Throws<ArgumentException>(() => new ReportTemplate(
                "Bad Id",
                "Annual report",
                1,
                new List<TemplateSection>
                {
                    new TemplateSection("summary", "Summary", new List<TemplateField> { TaggedField("org-name", "mission") }),
                }));

            Assert.Equal(
                "Template id 'Bad Id' must match ^[a-z0-9][a-z0-9-]{0,63}$.",
                error.Message);
        }

        /// <summary>The section id message is exactly the text #872 fixes.</summary>
        [Fact]
        public void TemplateSection_InvalidId_MessageExact()
        {
            ArgumentException error = Assert.Throws<ArgumentException>(() => new TemplateSection(
                "Bad Id",
                "Summary",
                new List<TemplateField> { TaggedField("org-name", "mission") }));

            Assert.Equal(
                "Template section id 'Bad Id' must match ^[a-z0-9][a-z0-9-]{0,63}$.",
                error.Message);
        }

        /// <summary>The field id message is exactly the text #872 fixes.</summary>
        [Fact]
        public void TemplateField_InvalidId_MessageExact()
        {
            ArgumentException error = Assert.Throws<ArgumentException>(() => TaggedField("Bad Id", "mission"));

            Assert.Equal(
                "Template field id 'Bad Id' must match ^[a-z0-9][a-z0-9-]{0,63}$.",
                error.Message);
        }

        /// <summary>A section with no fields is rejected.</summary>
        [Fact]
        public void TemplateSection_EmptyFields_Throws()
        {
            Assert.Throws<ArgumentException>(() => new TemplateSection(
                "summary",
                "Summary",
                new List<TemplateField>()));
        }

        /// <summary>A finding needs a real severity; None is the undetermined value and is rejected.</summary>
        [Fact]
        public void MappingFinding_NoneSeverity_Throws()
        {
            Assert.Throws<ArgumentException>(() => new MappingFinding(
                FindingCodes.MissingRequired,
                FindingSeverity.None,
                "A required field has no value.",
                "org-name",
                null));
        }

        /// <summary>A finding renders its severity, code, message and field id.</summary>
        [Fact]
        public void MappingFinding_ToString_NamesSeverityCodeAndField()
        {
            MappingFinding finding = new MappingFinding(
                FindingCodes.OverLimit,
                FindingSeverity.Warning,
                "The value is too long.",
                "org-name",
                null);

            Assert.Equal("[Warning] over-limit: The value is too long. (org-name)", finding.ToString());
        }

        /// <summary>A clock with a non-zero offset is rejected, so every time is UTC.</summary>
        [Fact]
        public void FixedGrantClock_NonUtcOffset_Throws()
        {
            Assert.Throws<ArgumentException>(() => new FixedGrantClock(
                new DateTimeOffset(2026, 1, 2, 3, 4, 5, TimeSpan.FromHours(2))));
        }

        /// <summary>An answer version with a non-zero offset is rejected.</summary>
        [Fact]
        public void AnswerVersion_NonUtcCreatedAt_Throws()
        {
            Assert.Throws<ArgumentException>(() => new AnswerVersion(
                1,
                "We serve.",
                "Alex",
                new DateTimeOffset(2026, 1, 2, 3, 4, 5, TimeSpan.FromHours(-5)),
                null));
        }

        /// <summary>Whitespace counting treats a hyphenated word and a number as one word each.</summary>
        [Fact]
        public void WordCounter_Whitespace_CountsHyphenatedAndNumbers()
        {
            Assert.Equal(4, WordCounter.Count("A well-known 2026 plan.", WordCounting.Whitespace));
        }

        /// <summary>Unicode counting splits on punctuation but keeps a hyphen and an apostrophe inside a word.</summary>
        [Fact]
        public void WordCounter_Unicode_SplitsPunctuation()
        {
            Assert.Equal(4, WordCounter.Count("A well-known 2026 plan.", WordCounting.Unicode));
            Assert.Equal(3, WordCounter.Count("Don't stop, now.", WordCounting.Unicode));
        }

        /// <summary>Word counting needs a real mode; None is the undetermined value and is rejected.</summary>
        [Fact]
        public void WordCounter_None_Throws()
        {
            Assert.Throws<ArgumentException>(() => WordCounter.Count("A plan.", WordCounting.None));
        }

        /// <summary>The bank JSON is identical on every call, and in the documented order.</summary>
        [Fact]
        public void AnswerBank_ToJson_ByteIdenticalAcrossCalls()
        {
            InMemoryAnswerBankStore store = new InMemoryAnswerBankStore();
            store.Save(new Answer(
                "a",
                "Mission",
                new List<string> { "Board" },
                new List<AnswerVersion> { Version(1, "We serve.") },
                1,
                false));
            store.Save(new Answer(
                "b",
                "Budget",
                new List<string>(),
                new List<AnswerVersion> { Version(1, "Spend well.") },
                1,
                true));
            AnswerBank bank = new AnswerBank(store, new FixedGrantClock(Written));

            string first = bank.ToJson();
            string second = bank.ToJson();

            Assert.Equal(first, second, new OrdinalComparer());
            Assert.Equal(
                "{\n"
                + "  \"schemaVersion\": 1,\n"
                + "  \"answers\": [\n"
                + "    {\n"
                + "      \"id\": \"a\",\n"
                + "      \"title\": \"Mission\",\n"
                + "      \"tags\": [\"board\"],\n"
                + "      \"latestVersion\": 1,\n"
                + "      \"retired\": false,\n"
                + "      \"versions\": [\n"
                + "        {\n"
                + "          \"version\": 1,\n"
                + "          \"text\": \"We serve.\",\n"
                + "          \"authorLabel\": \"Alex\",\n"
                + "          \"createdAt\": \"2026-01-02T03:04:05.0000000\\u002B00:00\",\n"
                + "          \"wordCount\": 2,\n"
                + "          \"usedForNote\": null\n"
                + "        }\n"
                + "      ]\n"
                + "    },\n"
                + "    {\n"
                + "      \"id\": \"b\",\n"
                + "      \"title\": \"Budget\",\n"
                + "      \"tags\": [],\n"
                + "      \"latestVersion\": 1,\n"
                + "      \"retired\": true,\n"
                + "      \"versions\": [\n"
                + "        {\n"
                + "          \"version\": 1,\n"
                + "          \"text\": \"Spend well.\",\n"
                + "          \"authorLabel\": \"Alex\",\n"
                + "          \"createdAt\": \"2026-01-02T03:04:05.0000000\\u002B00:00\",\n"
                + "          \"wordCount\": 2,\n"
                + "          \"usedForNote\": null\n"
                + "        }\n"
                + "      ]\n"
                + "    }\n"
                + "  ]\n"
                + "}",
                first);
        }

        /// <summary>The bank JSON does not change with the current culture, so a Gregorian year is always written.</summary>
        [Fact]
        public void AnswerBank_ToJson_IgnoresCurrentCulture()
        {
            InMemoryAnswerBankStore store = new InMemoryAnswerBankStore();
            store.Save(new Answer(
                "a",
                "Mission",
                new List<string>(),
                new List<AnswerVersion> { Version(1, "We serve.") },
                1,
                false));
            AnswerBank bank = new AnswerBank(store, new FixedGrantClock(Written));
            string expected = bank.ToJson();

            CultureInfo original = CultureInfo.CurrentCulture;
            try
            {
                CultureInfo.CurrentCulture = new CultureInfo("th-TH");
                string underThai = bank.ToJson();

                Assert.Equal(expected, underThai, new OrdinalComparer());
                Assert.Contains("\"createdAt\": \"2026-01-02T03:04:05.0000000\\u002B00:00\"", underThai, StringComparison.Ordinal);
            }
            finally
            {
                CultureInfo.CurrentCulture = original;
            }
        }

        /// <summary>The template JSON is identical on every call and writes every field property.</summary>
        [Fact]
        public void ReportTemplate_ToJson_ByteIdenticalAcrossCalls()
        {
            ReportTemplate template = new ReportTemplate(
                "annual",
                "Annual report",
                1,
                new List<TemplateSection>
                {
                    new TemplateSection(
                        "summary",
                        "Summary",
                        new List<TemplateField>
                        {
                            new TemplateField(
                                "org-name",
                                "Organization name",
                                FieldType.Text,
                                true,
                                "organization.name",
                                null,
                                null,
                                new Limit(60, LimitUnit.Characters)),
                        }),
                });

            string first = template.ToJson();
            string second = template.ToJson();

            Assert.Equal(first, second, new OrdinalComparer());
            Assert.Contains("\"sourcePath\": \"organization.name\"", first, StringComparison.Ordinal);
            Assert.Contains("\"bankTag\": null", first, StringComparison.Ordinal);
            Assert.Contains("\"unit\": \"characters\"", first, StringComparison.Ordinal);
        }

        /// <summary>The in-memory store returns every answer in id order, whatever the save order.</summary>
        [Fact]
        public void InMemoryStore_All_OrderedById()
        {
            InMemoryAnswerBankStore store = new InMemoryAnswerBankStore();
            store.Save(new Answer(
                "b",
                "Budget",
                new List<string>(),
                new List<AnswerVersion> { Version(1, "Spend well.") },
                1,
                false));
            store.Save(new Answer(
                "a",
                "Mission",
                new List<string>(),
                new List<AnswerVersion> { Version(1, "We serve.") },
                1,
                false));

            IReadOnlyList<Answer> all = store.All();

            Assert.Equal(2, all.Count);
            Assert.Equal("a", all[0].Id);
            Assert.Equal("b", all[1].Id);
        }

        /// <summary>The in-memory store rejects a blank id, because an id is always known.</summary>
        [Fact]
        public void InMemoryStore_BlankId_Throws()
        {
            InMemoryAnswerBankStore store = new InMemoryAnswerBankStore();

            Assert.Throws<ArgumentException>(() => store.Find(" "));
        }

        /// <summary>A format error names its line and column.</summary>
        [Fact]
        public void GrantKitFormatException_MessageNamesPosition()
        {
            GrantKitFormatException error = new GrantKitFormatException("Unexpected token.", 4, 12);

            Assert.Equal("line 4, column 12: Unexpected token.", error.Message);
            Assert.Equal(4, error.line);
            Assert.Equal(12, error.column);
        }

        private static AnswerVersion Version(int number, string text)
        {
            return new AnswerVersion(number, text, "Alex", Written, null);
        }

        private static TemplateField TaggedField(string id, string tag)
        {
            return new TemplateField(id, "Organization name", FieldType.Text, true, null, tag, null, null);
        }

        private sealed class OrdinalComparer : IEqualityComparer<string>
        {
            public bool Equals(string? x, string? y)
            {
                return string.Equals(x, y, StringComparison.Ordinal);
            }

            public int GetHashCode(string value)
            {
                return StringComparer.Ordinal.GetHashCode(value);
            }
        }
    }
}
