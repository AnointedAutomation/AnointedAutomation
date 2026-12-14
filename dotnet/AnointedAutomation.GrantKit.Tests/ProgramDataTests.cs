// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using AnointedAutomation.GrantKit.Mapping;
using AnointedAutomation.GrantKit.Templates;
using Xunit;

namespace AnointedAutomation.GrantKit.Tests
{
    /// <summary>
    /// Tests the program data: JSON in, values found by a dotted path with optional sequence indexes, and a bad path or
    /// a duplicate key refused before a report is made.
    /// </summary>
    public sealed class ProgramDataTests
    {
        /// <summary>Supplies each invalid path to the theory.</summary>
        /// <returns>One row per path.</returns>
        public static IEnumerable<object[]> InvalidPaths()
        {
            yield return new object[] { string.Empty };
            yield return new object[] { "   " };
            yield return new object[] { "organization..name" };
            yield return new object[] { "organization." };
            yield return new object[] { ".name" };
            yield return new object[] { "programs[" };
            yield return new object[] { "programs[]" };
            yield return new object[] { "programs[x]" };
            yield return new object[] { "programs[0" };
        }

        /// <summary>Proves blank JSON is an argument error, because an empty file is a mistake, not empty data.</summary>
        [Fact]
        public void FromJson_Blank_Throws()
        {
            Assert.Throws<ArgumentException>(() => ProgramData.FromJson("  \n "));
        }

        /// <summary>Proves a JSON object that repeats a key fails with the line of the repeat.</summary>
        [Fact]
        public void FromJson_DuplicateKey_ThrowsWithPosition()
        {
            GrantKitFormatException error = Assert.Throws<GrantKitFormatException>(
                () => ProgramData.FromJson("{ \"a\": 1,\n  \"a\": 2 }"));

            Assert.Equal(2, error.line);
            Assert.Contains("'a'", error.Message, StringComparison.Ordinal);
        }

        /// <summary>Proves a dotted path finds a value inside nested objects.</summary>
        [Fact]
        public void Find_DottedPath_ReturnsScalar()
        {
            ProgramData data = ProgramData.FromJson(
                "{ \"organization\": { \"name\": \"Grace Table\" } }");

            TemplateNode? node = data.Find("organization.name");

            Assert.NotNull(node);
            Assert.Equal("Grace Table", node.Scalar);
        }

        /// <summary>Proves a bracketed index takes one item of a sequence, and a later key reads inside that item.</summary>
        [Fact]
        public void Find_ArrayIndex_ReturnsItem()
        {
            ProgramData data = ProgramData.FromJson(
                "{ \"programs\": [ { \"name\": \"pantry\" }, { \"name\": \"tutoring\" } ] }");

            Assert.Equal("pantry", data.Find("programs[0].name")!.Scalar);
            Assert.Equal("tutoring", data.Find("programs[1].name")!.Scalar);
        }

        /// <summary>Proves a path with no value returns null, which the mapper reports as a finding.</summary>
        [Fact]
        public void Find_AbsentPath_ReturnsNull()
        {
            ProgramData data = ProgramData.FromJson("{ \"organization\": { \"name\": \"Grace Table\" } }");

            Assert.Null(data.Find("organization.mission"));
            Assert.Null(data.Find("results.served"));
            Assert.Null(data.Find("programs[3]"));
        }

        /// <summary>Proves a malformed path is refused at once, and the message names the path.</summary>
        /// <param name="path">The invalid path.</param>
        [Theory]
        [MemberData(nameof(InvalidPaths))]
        public void Find_InvalidPath_Throws(string path)
        {
            ProgramData data = ProgramData.FromJson("{ \"organization\": { \"name\": \"Grace Table\" } }");

            ArgumentException error = Assert.Throws<ArgumentException>(() => data.Find(path));

            Assert.Contains("path", error.Message, StringComparison.Ordinal);
            Assert.False(string.IsNullOrWhiteSpace(error.Message));
        }
    }
}
