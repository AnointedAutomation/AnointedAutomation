// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.IO;
using System.Text.Json;
using AnointedAutomation.GrantKit.Mapping;
using Xunit;

namespace AnointedAutomation.GrantKit.Tests
{
    /// <summary>Covers #918: resolution returns every matching element flattened in document order, or the prefix
    /// where it stopped.</summary>
    public class PathResolverTests
    {
        /// <summary>Proves a filter that matches one program returns its participants.</summary>
        [Fact]
        public void Resolve_Filter_ReturnsOneValue()
        {
            using JsonDocument data = JsonDocument.Parse(Fixtures.ProgramData());

            PathResult result = PathResolver.Resolve(
                DataPath.Parse("programs[name=Youth].participants"),
                data.RootElement);

            Assert.True(result.found);
            Assert.Single(result.Values);
            Assert.Equal(40, result.Values[0].GetInt32());
        }

        /// <summary>Proves the all-items selector keeps both values in document order.</summary>
        [Fact]
        public void Resolve_All_ReturnsInOrder()
        {
            using JsonDocument data = JsonDocument.Parse(Fixtures.ProgramData());

            PathResult result = PathResolver.Resolve(DataPath.Parse("programs[*].participants"), data.RootElement);

            Assert.True(result.found);
            Assert.Equal(2, result.Values.Count);
            Assert.Equal(40, result.Values[0].GetInt32());
            Assert.Equal(25, result.Values[1].GetInt32());
        }

        /// <summary>Proves a missing property is not found, and the result names where it stopped.</summary>
        [Fact]
        public void Resolve_MissingProperty_NotFoundWithFailedAt()
        {
            using JsonDocument data = JsonDocument.Parse(Fixtures.ProgramData());

            PathResult result = PathResolver.Resolve(DataPath.Parse("evaluation.method"), data.RootElement);

            Assert.False(result.found);
            Assert.Equal("evaluation", result.FailedAt);
            Assert.Empty(result.Values);
        }

        /// <summary>Proves an index past the end is not found.</summary>
        [Fact]
        public void Resolve_IndexOutOfRange_NotFound()
        {
            using JsonDocument data = JsonDocument.Parse(Fixtures.ProgramData());

            PathResult result = PathResolver.Resolve(DataPath.Parse("programs[7].name"), data.RootElement);

            Assert.False(result.found);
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

        /// <summary>Proves a profile path reaches no value until #877 adds the organization profile.</summary>
        [Fact]
        public void Resolve_Profile_NotFound()
        {
            using JsonDocument data = JsonDocument.Parse(Fixtures.ProgramData());

            PathResult result = PathResolver.Resolve(DataPath.Parse("profile.name"), data.RootElement);

            Assert.False(result.found);
            Assert.Equal("profile", result.FailedAt);
        }

        /// <summary>Proves a document that is not an object is not found, not an exception.</summary>
        [Fact]
        public void Resolve_NonObjectRoot_NotFound()
        {
            using JsonDocument data = JsonDocument.Parse("[1, 2]");

            PathResult result = PathResolver.Resolve(DataPath.Parse("organization.name"), data.RootElement);

            Assert.False(result.found);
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

        /// <summary>Proves a null path is refused.</summary>
        [Fact]
        public void Resolve_Null_Throws()
        {
            using JsonDocument data = JsonDocument.Parse(Fixtures.ProgramData());

            Assert.Throws<ArgumentNullException>(() => PathResolver.Resolve(null!, data.RootElement));
        }
    }

    /// <summary>Reads the fixtures the tests of #918, #922 and #879 share.</summary>
    internal static class Fixtures
    {
        internal static string ProgramData()
        {
            return File.ReadAllText(Path.Combine(
                AppContext.BaseDirectory,
                "Fixtures",
                "program-data",
                "two-programs.json"));
        }

        internal static string Template()
        {
            return File.ReadAllText(Path.Combine(
                AppContext.BaseDirectory,
                "Fixtures",
                "templates",
                "mapper-template.json"));
        }

        internal static string Bank()
        {
            return File.ReadAllText(Path.Combine(FixtureRoot(), "bank", "answers.json"));
        }

        internal static string ProgramData(string organization)
        {
            return File.ReadAllText(Path.Combine(FixtureRoot(), "program-data", organization + ".json"));
        }

        internal static string Profile(string organization)
        {
            return File.ReadAllText(Path.Combine(FixtureRoot(), "profiles", organization + ".json"));
        }

        internal static string Template(string fileName)
        {
            return File.ReadAllText(Path.Combine(FixtureRoot(), "templates", fileName));
        }

        internal static string Golden(string fileName)
        {
            return File.ReadAllText(Path.Combine(FixtureRoot(), "golden", fileName));
        }

        internal static string FixtureRoot()
        {
            return Path.Combine(AppContext.BaseDirectory, "Fixtures");
        }
    }
}
