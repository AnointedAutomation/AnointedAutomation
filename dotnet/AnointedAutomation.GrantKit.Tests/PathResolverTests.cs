// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text.Json;
using AnointedAutomation.GrantKit.Bank;
using AnointedAutomation.GrantKit.Mapping;
using Xunit;

namespace AnointedAutomation.GrantKit.Tests
{
    /// <summary>
    /// Proves the resolver over the two-program fixture: a filter finds one item, <c>[*]</c> finds every item in
    /// document order, and a missing property or an index past the end is a not-found result with the path prefix.
    /// </summary>
    public sealed class PathResolverTests
    {

        /// <summary>Proves <c>[*]</c> returns every item, in the order the data writes them.</summary>
        [Fact]
        public void Resolve_All_ReturnsInOrder()
        {
            using JsonDocument document = Fixture();

            PathResult result = PathResolver.Resolve(
                DataPath.Parse("programs[*].participants"),
                document.RootElement);

            Assert.True(result.found);
            Assert.Equal(2, result.Values.Count);
            Assert.Equal(40m, result.Values[0].GetDecimal());
            Assert.Equal(25m, result.Values[1].GetDecimal());
        }

        /// <summary>Proves a money value keeps its decimal digits.</summary>
        [Fact]
        public void Resolve_Budget_KeepsDecimal()
        {
            using JsonDocument data = JsonDocument.Parse(Fixtures.ProgramData());

            PathResult result = PathResolver.Resolve(
                DataPath.Parse("programs[name=Youth].budget"),
                data.RootElement);

            Assert.True(result.found);
            Assert.Equal(12000.50m, result.Values[0].GetDecimal());
        }

        /// <summary>Proves a filter compares with the ordinal rule, so another case does not match.</summary>
        [Fact]
        public void Resolve_FilterIsOrdinal_NotFound()
        {
            using JsonDocument data = JsonDocument.Parse(Fixtures.ProgramData());

            PathResult result = PathResolver.Resolve(
                DataPath.Parse("programs[name=youth].participants"),
                data.RootElement);

            Assert.False(result.found);
        }
        /// <summary>Proves a filter on a name resolves exactly the one program it names.</summary>
        [Fact]
        public void Resolve_Filter_ReturnsOneValue()
        {
            using JsonDocument document = Fixture();

            PathResult result = PathResolver.Resolve(
                DataPath.Parse("programs[name=Youth].participants"),
                document.RootElement);

            Assert.True(result.found);
            Assert.Equal(40m, Assert.Single(result.Values).GetDecimal());
            Assert.Null(result.FailedAt);
        }

        /// <summary>Proves an index past the end of the sequence is not found, not an error.</summary>
        [Fact]
        public void Resolve_IndexOutOfRange_NotFound()
        {
            using JsonDocument document = Fixture();

            PathResult result = PathResolver.Resolve(
                DataPath.Parse("programs[7].participants"),
                document.RootElement);

            Assert.False(result.found);
            Assert.Empty(result.Values);
            Assert.Equal("programs[7]", result.FailedAt);
        }

        /// <summary>Proves an index inside the array returns that item's property.</summary>
        [Fact]
        public void Resolve_Index_ReturnsValue()
        {
            using JsonDocument data = JsonDocument.Parse(Fixtures.ProgramData());

            PathResult result = PathResolver.Resolve(DataPath.Parse("programs[1].name"), data.RootElement);

            Assert.True(result.found);
            Assert.Equal("Seniors", result.Values[0].GetString());
        }

        /// <summary>Proves a missing property is not found and names the canonical prefix where the walk stopped.</summary>
        [Fact]
        public void Resolve_MissingProperty_NotFoundWithFailedAt()
        {
            using JsonDocument document = Fixture();

            PathResult result = PathResolver.Resolve(
                DataPath.Parse("programs[name=Youth].staff"),
                document.RootElement);

            Assert.False(result.found);
            Assert.Empty(result.Values);
            Assert.Equal("programs[name=Youth].staff", result.FailedAt);
        }

        /// <summary>Proves a missing root property is not found and names that root as where the walk stopped.</summary>
        [Fact]
        public void Resolve_MissingRoot_NotFoundWithFailedAt()
        {
            using JsonDocument data = JsonDocument.Parse(Fixtures.ProgramData());

            PathResult result = PathResolver.Resolve(DataPath.Parse("evaluation.method"), data.RootElement);

            Assert.False(result.found);
            Assert.Equal("evaluation", result.FailedAt);
            Assert.Empty(result.Values);
        }

        /// <summary>Proves a document that is not an object is not found, not an exception.</summary>
        [Fact]
        public void Resolve_NonObjectRoot_NotFound()
        {
            using JsonDocument data = JsonDocument.Parse("[1, 2]");

            PathResult result = PathResolver.Resolve(DataPath.Parse("organization.name"), data.RootElement);

            Assert.False(result.found);
        }

        /// <summary>Proves a null path is refused.</summary>
        [Fact]
        public void Resolve_Null_Throws()
        {
            using JsonDocument data = JsonDocument.Parse(Fixtures.ProgramData());

            Assert.Throws<ArgumentNullException>(() => PathResolver.Resolve(null!, data.RootElement));
        }

        /// <summary>Proves the profile root finds nothing in plain program data, because the resolver carries no profile.</summary>
        [Fact]
        public void Resolve_Profile_NotFound()
        {
            using JsonDocument data = JsonDocument.Parse(Fixtures.ProgramData());

            PathResult result = PathResolver.Resolve(DataPath.Parse("profile.name"), data.RootElement);

            Assert.False(result.found);
            Assert.Equal("profile", result.FailedAt);
        }

        private static JsonDocument Fixture()
        {
            string path = Path.Combine(
                AppContext.BaseDirectory,
                "Fixtures",
                "program-data",
                "two-programs.json");
            return JsonDocument.Parse(File.ReadAllText(path));
        }
    }

    /// <summary>Reads the fixtures the tests of #918, #922 and #879 share.</summary>
    internal static class Fixtures
    {

        internal static string Bank()
        {
            return File.ReadAllText(Path.Combine(FixtureRoot(), "bank", "answers.json"));
        }

        internal static InMemoryAnswerBankStore BankStore()
        {
            InMemoryAnswerBankStore store = new InMemoryAnswerBankStore();
            using (JsonDocument document = JsonDocument.Parse(Bank()))
            {
                JsonElement root = document.RootElement;
                JsonElement answers = root.GetProperty("answers");
                foreach (JsonElement answer in answers.EnumerateArray())
                {
                    List<string> tags = new List<string>();
                    foreach (JsonElement tag in answer.GetProperty("tags").EnumerateArray())
                    {
                        tags.Add(RequiredString(tag));
                    }

                    List<AnswerVersion> versions = new List<AnswerVersion>();
                    foreach (JsonElement version in answer.GetProperty("versions").EnumerateArray())
                    {
                        string createdAt = RequiredString(version.GetProperty("createdAt"));
                        DateTimeOffset created = DateTimeOffset.Parse(
                            createdAt,
                            CultureInfo.InvariantCulture,
                            DateTimeStyles.RoundtripKind);
                        string? usedForNote;
                        JsonElement note = version.GetProperty("usedForNote");
                        if (note.ValueKind == JsonValueKind.Null)
                        {
                            usedForNote = null;
                        }
                        else
                        {
                            usedForNote = RequiredString(note);
                        }

                        versions.Add(new AnswerVersion(
                            version.GetProperty("version").GetInt32(),
                            RequiredString(version.GetProperty("text")),
                            RequiredString(version.GetProperty("authorLabel")),
                            created,
                            usedForNote));
                    }

                    store.Save(new Answer(
                        RequiredString(answer.GetProperty("id")),
                        RequiredString(answer.GetProperty("title")),
                        tags,
                        versions,
                        answer.GetProperty("latestVersion").GetInt32(),
                        answer.GetProperty("retired").GetBoolean()));
                }
            }

            return store;
        }

        internal static string FixtureRoot()
        {
            return Path.Combine(AppContext.BaseDirectory, "Fixtures");
        }

        internal static string Golden(string fileName)
        {
            return File.ReadAllText(Path.Combine(FixtureRoot(), "golden", fileName));
        }

        internal static string Profile(string organization)
        {
            return File.ReadAllText(Path.Combine(FixtureRoot(), "profiles", organization + ".json"));
        }
        internal static string ProgramData()
        {
            return File.ReadAllText(Path.Combine(
                AppContext.BaseDirectory,
                "Fixtures",
                "program-data",
                "two-programs.json"));
        }

        internal static string ProgramData(string organization)
        {
            return File.ReadAllText(Path.Combine(FixtureRoot(), "program-data", organization + ".json"));
        }

        internal static string Template()
        {
            return File.ReadAllText(Path.Combine(
                AppContext.BaseDirectory,
                "Fixtures",
                "templates",
                "mapper-template.json"));
        }

        internal static string Template(string fileName)
        {
            return File.ReadAllText(Path.Combine(FixtureRoot(), "templates", fileName));
        }

        private static string RequiredString(JsonElement element)
        {
            if (element.ValueKind != JsonValueKind.String)
            {
                throw new InvalidOperationException("The fixture value is not text.");
            }

            string? text = element.GetString();
            if (text == null)
            {
                throw new InvalidOperationException("The fixture text is null.");
            }

            return text;
        }
    }
}
