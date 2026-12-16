// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using AnointedAutomation.GrantKit.Mapping;
using Xunit;

namespace AnointedAutomation.GrantKit.Tests
{
    /// <summary>
    /// Proves the program data path grammar: a filter path round-trips its canonical text, and a bad character or an
    /// unclosed bracket is refused with the index of the problem.
    /// </summary>
    public sealed class DataPathTests
    {
        /// <summary>Proves a filter path parses and writes the same canonical text back, so the grammar is stable.</summary>
        [Fact]
        public void Parse_Filter_Canonical()
        {
            DataPath path = DataPath.Parse("programs[name=Youth].participants");

            Assert.Equal("programs[name=Youth].participants", path.ToString());
            Assert.Equal("programs", path.Root);
            Assert.Equal(2, path.Segments.Count);
            Assert.Equal(SelectorKind.Filter, path.Segments[0].selector);
            Assert.Equal("name", path.Segments[0].FilterName);
            Assert.Equal("Youth", path.Segments[0].FilterValue);
        }

        /// <summary>Proves a character no segment or selector can hold fails the try, and the error names its index.</summary>
        [Fact]
        public void TryParse_BadChar_ReturnsErrorWithIndex()
        {
            DataPath? path;
            string? error;

            bool parsed = DataPath.TryParse("programs.participants!", out path, out error);

            Assert.False(parsed);
            Assert.Null(path);
            Assert.NotNull(error);
            Assert.Contains("index 21", error, StringComparison.Ordinal);
        }

        /// <summary>Proves a digit where a segment name must start fails the try and names the character index.</summary>
        [Fact]
        public void TryParse_DigitStart_ReturnsErrorWithIndex()
        {
            DataPath? path;
            string? error;

            bool parsed = DataPath.TryParse("programs.0name", out path, out error);

            Assert.False(parsed);
            Assert.Null(path);
            Assert.NotNull(error);
            Assert.Contains("index 9", error, StringComparison.Ordinal);
        }

        /// <summary>Proves an index without a closing bracket throws, so a broken path never reaches the resolver.</summary>
        [Fact]
        public void Parse_UnclosedBracket_Throws()
        {
            ArgumentException error = Assert.Throws<ArgumentException>(() => DataPath.Parse("programs[0"));

            Assert.Contains("programs[0", error.Message, StringComparison.Ordinal);
        }

        /// <summary>Proves a blank path is refused.</summary>
        [Fact]
        public void Parse_Blank_Throws()
        {
            Assert.Throws<ArgumentException>(() => DataPath.Parse(string.Empty));
        }

        /// <summary>Proves a null path is refused.</summary>
        [Fact]
        public void Parse_Null_Throws()
        {
            Assert.Throws<ArgumentNullException>(() => DataPath.Parse(null!));
        }

        /// <summary>Proves the all-items selector round-trips its canonical text.</summary>
        [Fact]
        public void Parse_All_Canonical()
        {
            DataPath path = DataPath.Parse("programs[*].budget");

            Assert.Equal(SelectorKind.All, path.Segments[0].selector);
            Assert.Equal("programs[*].budget", path.ToString());
        }

        /// <summary>Proves an index selector keeps its position.</summary>
        [Fact]
        public void Parse_Index_Canonical()
        {
            DataPath path = DataPath.Parse("programs[1].name");

            Assert.Equal(SelectorKind.Index, path.Segments[0].selector);
            Assert.Equal(1, path.Segments[0].index);
            Assert.Equal("programs[1].name", path.ToString());
        }

        /// <summary>Proves a path that ends with a dot is refused.</summary>
        [Fact]
        public void Parse_TrailingDot_Throws()
        {
            Assert.Throws<ArgumentException>(() => DataPath.Parse("programs."));
        }

        /// <summary>Proves an empty selector is refused.</summary>
        [Fact]
        public void Parse_EmptySelector_Throws()
        {
            Assert.Throws<ArgumentException>(() => DataPath.Parse("programs[]"));
        }

        /// <summary>Proves a filter without '=' is refused.</summary>
        [Fact]
        public void Parse_FilterWithoutEquals_Throws()
        {
            Assert.Throws<ArgumentException>(() => DataPath.Parse("programs[name]"));
        }

        /// <summary>Proves the first segment is the root, so a resolver reads it from the document root.</summary>
        [Fact]
        public void Parse_FirstSegment_IsRoot()
        {
            DataPath path = DataPath.Parse("organization.name");

            Assert.Equal("organization", path.Root);
            Assert.Equal("organization.name", path.ToString());
        }
    }
}
