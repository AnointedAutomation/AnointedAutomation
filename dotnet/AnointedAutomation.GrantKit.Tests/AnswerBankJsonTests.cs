// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text.Json;
using AnointedAutomation.GrantKit;
using AnointedAutomation.GrantKit.Bank;
using Xunit;

namespace AnointedAutomation.GrantKit.Tests
{
    /// <summary>Covers #873: the schema-versioned, lossless and deterministic JSON export and import of the whole bank.</summary>
    public class AnswerBankJsonTests
    {
        private static readonly DateTimeOffset ClockNow = new DateTimeOffset(2026, 6, 1, 0, 0, 0, TimeSpan.Zero);

        /// <summary>Proves export, import, export gives byte-identical JSON, so a saved bank loses nothing.</summary>
        [Fact]
        public void ExportImportExport_ByteIdentical()
        {
            AnswerBank bank = TwoAnswerBank();
            string first = AnswerBankJson.Export(bank);

            AnswerBank imported = AnswerBankJson.Import(
                first,
                new InMemoryAnswerBankStore(),
                new FixedGrantClock(new DateTimeOffset(2026, 12, 10, 0, 0, 0, TimeSpan.Zero)));
            string second = AnswerBankJson.Export(imported);

            Assert.Equal(first, second);
            Assert.Equal("We help neighbours in need.", imported.Latest("mission").Text);
            Assert.Equal(2, imported.Latest("mission").version);
            Assert.Equal("The need is clear.", imported.Latest("need").Text);
        }

        /// <summary>Proves an unknown property is refused with its name and a line number, so a typo cannot pass as data.</summary>
        [Fact]
        public void Import_UnknownProperty_ThrowsWithLine()
        {
            string json = TwoAnswerBankJson().Replace(
                "\"title\": \"Mission\",",
                "\"title\": \"Mission\",\n      \"colour\": \"blue\",",
                StringComparison.Ordinal);

            GrantKitFormatException error = Assert.Throws<GrantKitFormatException>(() => Import(json));

            Assert.Contains("colour", error.Message);
            Assert.True(error.line > 0);
            Assert.Contains("answers[0]", error.Path);
        }

        /// <summary>Proves a file of another schema version is refused, so an older reader never misreads a newer bank.</summary>
        [Fact]
        public void Import_SchemaVersion2_Throws()
        {
            string json = TwoAnswerBankJson().Replace("\"schemaVersion\": 1", "\"schemaVersion\": 2", StringComparison.Ordinal);

            GrantKitFormatException error = Assert.Throws<GrantKitFormatException>(() => Import(json));

            Assert.Contains("schemaVersion", error.Message);
            Assert.Equal("$.schemaVersion", error.Path);
        }

        /// <summary>Proves malformed JSON keeps the parser's own position instead of becoming a format error.</summary>
        [Fact]
        public void Import_MalformedJson_ThrowsJsonException()
        {
            JsonException error = Assert.ThrowsAny<JsonException>(() => Import("{ \"schemaVersion\": 1, "));

            Assert.True(error.LineNumber != null);
        }

        /// <summary>Proves an import needs an empty store, so a file cannot silently merge into or overwrite answers.</summary>
        [Fact]
        public void Import_NonEmptyStore_Throws()
        {
            InMemoryAnswerBankStore store = new InMemoryAnswerBankStore();
            new AnswerBank(store, new FixedGrantClock(new DateTimeOffset(2026, 12, 10, 0, 0, 0, TimeSpan.Zero)))
                .Add("held", "Held", new List<string> { "held" }, "One.", "AF", null);

            ArgumentException error = Assert.Throws<ArgumentException>(
                () => AnswerBankJson.Import(
                    TwoAnswerBankJson(),
                    store,
                    new FixedGrantClock(new DateTimeOffset(2026, 12, 10, 0, 0, 0, TimeSpan.Zero))));

            Assert.Contains("empty", error.Message);
        }

        /// <summary>Proves a word count that does not match its text is refused, so a hand-edited file cannot pass.</summary>
        [Fact]
        public void Import_WordCountMismatch_Throws()
        {
            string json = TwoAnswerBankJson().Replace("\"wordCount\": 5", "\"wordCount\": 9", StringComparison.Ordinal);

            GrantKitFormatException error = Assert.Throws<GrantKitFormatException>(() => Import(json));

            Assert.Contains("wordCount", error.Message);
            Assert.Contains("wordCount", error.Path);
        }

        /// <summary>Proves the export writes the answers in id order whatever order they were added in.</summary>
        [Fact]
        public void Export_WritesAnswersInIdOrder()
        {
            AnswerBank bank = new AnswerBank(
                new InMemoryAnswerBankStore(),
                new FixedGrantClock(new DateTimeOffset(2026, 12, 10, 0, 0, 0, TimeSpan.Zero)));
            bank.Add("need", "Need", new List<string> { "need" }, "One.", "AF", null);
            bank.Add("mission", "Mission", new List<string> { "mission" }, "Two.", "AF", null);

            string json = AnswerBankJson.Export(bank);

            int mission = json.IndexOf("\"id\": \"mission\"", StringComparison.Ordinal);
            int need = json.IndexOf("\"id\": \"need\"", StringComparison.Ordinal);
            Assert.True(mission >= 0);
            Assert.True(need > mission);
        }

        /// <summary>Proves an import keeps a rollback: the latest pointer and every version come back as written.</summary>
        [Fact]
        public void Import_KeepsRollbackAndVersions()
        {
            AnswerBank bank = TwoAnswerBank();
            bank.Rollback("mission", 1);
            string json = AnswerBankJson.Export(bank);

            AnswerBank imported = Import(json);

            Assert.Equal(1, imported.Latest("mission").version);
            Assert.Equal("We help people in need.", imported.Latest("mission").Text);
            Assert.Equal("We help neighbours in need.", imported.Get("mission", 2).Text);
        }

        /// <summary>Proves an empty bank exports an empty answers array and imports back to an empty bank.</summary>
        [Fact]
        public void ExportImport_EmptyBank_RoundTrips()
        {
            AnswerBank bank = new AnswerBank(
                new InMemoryAnswerBankStore(),
                new FixedGrantClock(new DateTimeOffset(2026, 12, 10, 0, 0, 0, TimeSpan.Zero)));

            string json = AnswerBankJson.Export(bank);
            AnswerBank imported = Import(json);

            Assert.Contains("\"answers\": []", json);
            Assert.Empty(imported.FindByTags(new List<string> { "mission" }, TagMatch.Any));
        }

        /// <summary>Proves a duplicate answer id is refused with the id and the path of the second copy.</summary>
        [Fact]
        public void Import_DuplicateAnswerId_Throws()
        {
            string json = TwoAnswerBankJson().Replace("\"id\": \"need\"", "\"id\": \"mission\"", StringComparison.Ordinal);

            GrantKitFormatException error = Assert.Throws<GrantKitFormatException>(() => Import(json));

            Assert.Contains("mission", error.Message);
            Assert.Contains("twice", error.Message);
            Assert.Equal("$.answers[1].id", error.Path);
        }

        /// <summary>Proves a version numbering gap is refused with the versions path.</summary>
        [Fact]
        public void Import_VersionGap_Throws()
        {
            string json = TwoAnswerBankJson().Replace("\"version\": 2", "\"version\": 3", StringComparison.Ordinal);

            GrantKitFormatException error = Assert.Throws<GrantKitFormatException>(() => Import(json));

            Assert.Contains("versions", error.Path);
            Assert.Contains("numbered 1 up", error.Message);
        }

        /// <summary>Proves a latestVersion that is not one of the versions is refused with its own path.</summary>
        [Fact]
        public void Import_LatestVersionOutOfRange_Throws()
        {
            string json = TwoAnswerBankJson().Replace("\"latestVersion\": 2", "\"latestVersion\": 9", StringComparison.Ordinal);

            GrantKitFormatException error = Assert.Throws<GrantKitFormatException>(() => Import(json));

            Assert.Equal("$.answers[0].latestVersion", error.Path);
            Assert.Contains("latestVersion", error.Message);
        }

        /// <summary>Proves createdAt must use the exact ISO 8601 "O" form, so a lenient non-ISO date is refused.</summary>
        [Fact]
        public void Import_NonIsoCreatedAt_Throws()
        {
            string json = TwoAnswerBankJson().Replace(
                "2026-12-10T00:00:00.0000000+00:00",
                "12/01/2026",
                StringComparison.Ordinal);

            GrantKitFormatException error = Assert.Throws<GrantKitFormatException>(() => Import(json));

            Assert.Equal("$.answers[0].versions[0].createdAt", error.Path);
            Assert.Contains("createdAt", error.Message);
        }

        /// <summary>Proves a createdAt with a non-zero offset is refused as a format error, not an argument error.</summary>
        [Fact]
        public void Import_NonUtcCreatedAtOffset_Throws()
        {
            string json = TwoAnswerBankJson().Replace(
                "2026-12-10T00:00:00.0000000+00:00",
                "2026-12-10T00:00:00.0000000+02:00",
                StringComparison.Ordinal);

            GrantKitFormatException error = Assert.Throws<GrantKitFormatException>(() => Import(json));

            Assert.Equal("$.answers[0].versions[0].createdAt", error.Path);
            Assert.Contains("zero offset", error.Message);
        }

        /// <summary>Proves a missing required property is refused with the property name and path.</summary>
        [Fact]
        public void Import_MissingRequiredProperty_Throws()
        {
            string json = TwoAnswerBankJson().Replace(
                "          \"authorLabel\": \"AF\",\n",
                string.Empty,
                StringComparison.Ordinal);

            GrantKitFormatException error = Assert.Throws<GrantKitFormatException>(() => Import(json));

            Assert.Contains("authorLabel", error.Message);
            Assert.Equal("$.answers[0].versions[0].authorLabel", error.Path);
        }

        /// <summary>Proves wrong value kinds are refused at each property with its JSON path.</summary>
        [Fact]
        public void Import_WrongValueKinds_Throw()
        {
            AssertBadValue(
                "\"title\": \"Mission\"",
                "\"title\": 5",
                "must be a string",
                "$.answers[0].title");
            AssertBadValue(
                "\"retired\": false",
                "\"retired\": \"no\"",
                "must be true or false",
                "$.answers[0].retired");
            AssertBadValue(
                "\"latestVersion\": 2",
                "\"latestVersion\": \"two\"",
                "must be a whole number",
                "$.answers[0].latestVersion");
            AssertBadValue(
                "\"tags\": [\"board\", \"mission\"]",
                "\"tags\": \"mission\"",
                "must be an array of strings",
                "$.answers[0].tags");
            string badRoot = "{\n  \"schemaVersion\": 1,\n  \"answers\": {}\n}";
            GrantKitFormatException rootError = Assert.Throws<GrantKitFormatException>(() => Import(badRoot));
            Assert.Contains("must be an array", rootError.Message);
            Assert.Equal("$.answers", rootError.Path);
        }

        /// <summary>Proves the fixture bank loads to a store whose export is the fixture again, byte for byte, so a
        /// saved bank loses nothing.</summary>
        [Fact]
        public void Export_FixtureBank_MatchesFixture()
        {
            InMemoryAnswerBankStore store = Fixtures.BankStore();
            AnswerBank bank = new AnswerBank(store, new FixedGrantClock(ClockNow));

            Assert.Equal(Fixtures.Bank(), bank.ToJson());
        }

        /// <summary>Proves the fixture bank keeps every version, the retired flag, the used-for note and the latest
        /// pointer as written.</summary>
        [Fact]
        public void Fixture_KeepsVersionsRetiredAndLatestPointer()
        {
            InMemoryAnswerBankStore store = Fixtures.BankStore();
            AnswerBank bank = new AnswerBank(store, new FixedGrantClock(ClockNow));

            Answer mission = bank.FindByTags(new List<string> { "mission" }, TagMatch.All)[0];
            Assert.Equal(3, mission.Versions.Count);
            Assert.Equal(3, mission.latestVersion);
            Assert.Equal("Foundation report 2026", mission.Latest.UsedForNote);

            IReadOnlyList<Answer> tagged = bank.FindByTags(new List<string> { "mission" }, TagMatch.Any);
            Assert.Single(tagged);
            Assert.Equal("mission-2026", tagged[0].Id);

            Answer? retired = store.Find("retired-mission-draft");
            Assert.NotNull(retired);
            Assert.True(retired!.retired);
        }

        /// <summary>Proves two exports of the same bank are byte-identical, so a stored bank can be compared.</summary>
        [Fact]
        public void Export_TwoCalls_ByteIdentical()
        {
            AnswerBank bank = new AnswerBank(new InMemoryAnswerBankStore(), new FixedGrantClock(ClockNow));
            bank.FindByTags(new List<string> { "mission" }, TagMatch.Any);

            string first = bank.ToJson();
            string second = bank.ToJson();

            Assert.Equal(first, second);
        }

        /// <summary>Proves an empty bank exports an empty answers array under schema version 1.</summary>
        [Fact]
        public void Export_EmptyBank_WritesEmptyAnswersArray()
        {
            AnswerBank bank = new AnswerBank(new InMemoryAnswerBankStore(), new FixedGrantClock(ClockNow));

            string json = bank.ToJson();

            Assert.Contains("\"schemaVersion\": 1", json, StringComparison.Ordinal);
            Assert.Contains("\"answers\": []", json, StringComparison.Ordinal);
        }

        /// <summary>Proves the export writes the schema version and every answer property, so the file is complete.</summary>
        [Fact]
        public void Export_WritesSchemaVersionAndAnswerProperties()
        {
            AnswerBank bank = new AnswerBank(Fixtures.BankStore(), new FixedGrantClock(ClockNow));

            string json = bank.ToJson();

            Assert.StartsWith("{\n  \"schemaVersion\": 1,", json, StringComparison.Ordinal);
            Assert.Contains("\"id\": \"activities-2026\"", json, StringComparison.Ordinal);
            Assert.Contains("\"title\": \"Activities this quarter\"", json, StringComparison.Ordinal);
            Assert.Contains("\"tags\": [", json, StringComparison.Ordinal);
            Assert.Contains("\"versions\": [", json, StringComparison.Ordinal);
            Assert.Contains("\"latestVersion\": 3", json, StringComparison.Ordinal);
            Assert.Contains("\"retired\": true", json, StringComparison.Ordinal);
            Assert.Contains("\"wordCount\": ", json, StringComparison.Ordinal);
            Assert.Contains("\"usedForNote\": null", json, StringComparison.Ordinal);
        }

        /// <summary>Proves the export does not change with the current culture, so a Gregorian year is always
        /// written.</summary>
        [Fact]
        public void Export_IgnoresCurrentCulture()
        {
            InMemoryAnswerBankStore store = new InMemoryAnswerBankStore();
            store.Save(new Answer(
                "missions",
                "Mission",
                new List<string> { "mission" },
                new List<AnswerVersion> { new AnswerVersion(1, "We serve.", "Alex", new DateTimeOffset(2026, 1, 2, 3, 4, 5, TimeSpan.Zero), null) },
                1,
                false));
            AnswerBank bank = new AnswerBank(store, new FixedGrantClock(ClockNow));
            string expected = bank.ToJson();

            CultureInfo original = CultureInfo.CurrentCulture;
            try
            {
                CultureInfo.CurrentCulture = new CultureInfo("th-TH");
                string underThai = bank.ToJson();

                Assert.Equal(expected, underThai);
                Assert.Contains("\"createdAt\": \"2026-01-02T03:04:05.0000000+00:00\"", underThai, StringComparison.Ordinal);
            }
            finally
            {
                CultureInfo.CurrentCulture = original;
            }
        }

        private static void AssertBadValue(string oldValue, string newValue, string messagePart, string path)
        {
            string json = TwoAnswerBankJson().Replace(oldValue, newValue, StringComparison.Ordinal);

            GrantKitFormatException error = Assert.Throws<GrantKitFormatException>(() => Import(json));

            Assert.Contains(messagePart, error.Message);
            Assert.Equal(path, error.Path);
        }

        private static AnswerBank Import(string json)
        {
            return AnswerBankJson.Import(
                json,
                new InMemoryAnswerBankStore(),
                new FixedGrantClock(new DateTimeOffset(2026, 12, 10, 0, 0, 0, TimeSpan.Zero)));
        }

        private static AnswerBank TwoAnswerBank()
        {
            AnswerBank bank = new AnswerBank(
                new InMemoryAnswerBankStore(),
                new FixedGrantClock(new DateTimeOffset(2026, 12, 10, 0, 0, 0, TimeSpan.Zero)));
            bank.Add("mission", "Mission", new List<string> { "mission", "board" }, "We help people in need.", "AF", null);
            bank.AddVersion("mission", "We help neighbours in need.", "AF", "Example Trust");
            bank.Add("need", "Need", new List<string> { "need" }, "The need is clear.", "AF", null);
            return bank;
        }

        private static string TwoAnswerBankJson()
        {
            return AnswerBankJson.Export(TwoAnswerBank());
        }

        private static Answer Answer(string id, string title, string text)
        {
            List<string> tags = new List<string> { id };
            List<AnswerVersion> versions = new List<AnswerVersion>
            {
                new AnswerVersion(1, text, "staff", new DateTimeOffset(2026, 1, 1, 0, 0, 0, TimeSpan.Zero), null),
            };
            return new Answer(id, title, tags, versions, 1, false);
        }
    }
}
