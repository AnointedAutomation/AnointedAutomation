// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.IO;
using System.Text.Json;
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
}
