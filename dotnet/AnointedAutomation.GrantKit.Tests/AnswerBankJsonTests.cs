// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Text.Json;
using AnointedAutomation.GrantKit.Bank;
using Xunit;

namespace AnointedAutomation.GrantKit.Tests
{
    /// <summary>Covers #873: the schema-versioned, lossless and deterministic JSON of the whole bank.</summary>
    public class AnswerBankJsonTests
    {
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

        /// <summary>Proves two answers with the same id are refused, so an id still names exactly one answer.</summary>
        [Fact]
        public void Import_DuplicateId_Throws()
        {
            string json = TwoAnswerBankJson().Replace("\"id\": \"need\"", "\"id\": \"mission\"", StringComparison.Ordinal);

            GrantKitFormatException error = Assert.Throws<GrantKitFormatException>(() => Import(json));

            Assert.Contains("appears twice", error.Message);
            Assert.Equal("$.answers[1].id", error.Path);
        }

        /// <summary>Proves versions numbered with a gap are refused, so a version number is its place in the list.</summary>
        [Fact]
        public void Import_VersionGap_Throws()
        {
            string json = TwoAnswerBankJson().Replace("\"version\": 2,", "\"version\": 3,", StringComparison.Ordinal);

            GrantKitFormatException error = Assert.Throws<GrantKitFormatException>(() => Import(json));

            Assert.Contains("numbered 1 up with no gap", error.Message);
            Assert.Equal("$.answers[0].versions", error.Path);
        }

        /// <summary>Proves a latestVersion past the last version is refused, so the latest pointer always names a version.</summary>
        [Fact]
        public void Import_LatestVersionOutOfRange_Throws()
        {
            string json = TwoAnswerBankJson().Replace("\"latestVersion\": 2,", "\"latestVersion\": 3,", StringComparison.Ordinal);

            GrantKitFormatException error = Assert.Throws<GrantKitFormatException>(() => Import(json));

            Assert.Contains("latestVersion", error.Message);
            Assert.Equal("$.answers[0].latestVersion", error.Path);
            Assert.True(error.line > 0);
        }

        /// <summary>Proves a createdAt that is not the exported ISO 8601 form is refused, so a loose date cannot slip in.</summary>
        [Fact]
        public void Import_CreatedAtNotIso8601_Throws()
        {
            string json = WithFirstCreatedAt(TwoAnswerBankJson(), "12/01/2026");
            Assert.Contains("12/01/2026", json);

            GrantKitFormatException error = Assert.Throws<GrantKitFormatException>(() => Import(json));

            Assert.Contains("createdAt", error.Message);
            Assert.Equal("$.answers[0].versions[0].createdAt", error.Path);
            Assert.True(error.line > 0);
        }

        /// <summary>Proves an ISO 8601 instant without an offset is refused too, so only the exported form is read.</summary>
        [Fact]
        public void Import_CreatedAtWithoutOffset_Throws()
        {
            string json = WithFirstCreatedAt(TwoAnswerBankJson(), "2026-12-10T00:00:00");
            Assert.Contains("\"createdAt\": \"2026-12-10T00:00:00\"", json);

            GrantKitFormatException error = Assert.Throws<GrantKitFormatException>(() => Import(json));

            Assert.Contains("offset", error.Message);
            Assert.Equal("$.answers[0].versions[0].createdAt", error.Path);
        }

        /// <summary>Proves a missing required property is refused by name, so a hand-written file cannot leave a hole.</summary>
        [Fact]
        public void Import_MissingRequiredProperty_Throws()
        {
            string json = TwoAnswerBankJson().Replace(
                "      \"title\": \"Mission\",\n",
                string.Empty,
                StringComparison.Ordinal);

            GrantKitFormatException error = Assert.Throws<GrantKitFormatException>(() => Import(json));

            Assert.Contains("title", error.Message);
            Assert.Equal("$.answers[0].title", error.Path);
        }

        /// <summary>Proves a value of the wrong kind is refused, so a quoted flag is not read as a flag.</summary>
        [Fact]
        public void Import_BooleanAsString_Throws()
        {
            string json = TwoAnswerBankJson().Replace("\"retired\": false", "\"retired\": \"no\"", StringComparison.Ordinal);

            GrantKitFormatException error = Assert.Throws<GrantKitFormatException>(() => Import(json));

            Assert.Contains("true or false", error.Message);
            Assert.Equal("$.answers[0].retired", error.Path);
        }

        /// <summary>Proves a number written as a string is refused, so a quoted count is not read as a count.</summary>
        [Fact]
        public void Import_NumberAsString_Throws()
        {
            string json = TwoAnswerBankJson().Replace("\"wordCount\": 5", "\"wordCount\": \"5\"", StringComparison.Ordinal);

            GrantKitFormatException error = Assert.Throws<GrantKitFormatException>(() => Import(json));

            Assert.Contains("whole number", error.Message);
            Assert.Equal("$.answers[0].versions[0].wordCount", error.Path);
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

        /// <summary>Puts a value in the first createdAt of an exported bank, whatever form the export wrote.</summary>
        private static string WithFirstCreatedAt(string json, string value)
        {
            string marker = "\"createdAt\": \"";
            int start = json.IndexOf(marker, StringComparison.Ordinal);
            Assert.True(start >= 0);
            int end = json.IndexOf('"', start + marker.Length);
            Assert.True(end > start);
            return json.Substring(0, start + marker.Length) + value + json.Substring(end);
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
    }
}
