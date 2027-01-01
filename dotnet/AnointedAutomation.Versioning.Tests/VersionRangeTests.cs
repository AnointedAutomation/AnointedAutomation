// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using AnointedAutomation.Versioning;
using Xunit;

namespace AnointedAutomation.Versioning.Tests
{
    /// <summary>
    /// Unit tests for explicit semantic version ranges and their prerelease and boundary rules.
    /// </summary>
    public class VersionRangeTests
    {
        /// <summary>
        /// Proves that inclusive and exclusive boundaries are respected for a half-open range.
        /// </summary>
        /// <param name="text">The version to test.</param>
        /// <param name="expected">The expected containment result.</param>
        [Theory]
        [InlineData("1.0.0", true)]
        [InlineData("1.5.0", true)]
        [InlineData("2.0.0", false)]
        [InlineData("0.9.9", false)]
        public void Contains_InclusiveExclusiveBoundaries(string text, bool expected)
        {
            VersionRange range = new VersionRange(SemanticVersion.Parse("1.0.0"), true, SemanticVersion.Parse("2.0.0"), false, false);

            bool actual = range.Contains(SemanticVersion.Parse(text));

            Assert.Equal(expected, actual);
        }

        /// <summary>
        /// Proves that major version zero is compared numerically with no special meaning.
        /// </summary>
        [Fact]
        public void Contains_MajorZero_Numeric()
        {
            VersionRange range = new VersionRange(SemanticVersion.Parse("0.1.0"), true, SemanticVersion.Parse("0.2.0"), false, false);

            Assert.True(range.Contains(SemanticVersion.Parse("0.1.9")));
            Assert.False(range.Contains(SemanticVersion.Parse("0.2.0")));
        }

        /// <summary>
        /// Proves that prerelease versions are excluded unless the range explicitly includes them.
        /// </summary>
        [Fact]
        public void Contains_Prerelease_ExcludedUnlessIncluded()
        {
            VersionRange excluded = new VersionRange(SemanticVersion.Parse("1.0.0"), true, SemanticVersion.Parse("2.0.0"), false, false);
            VersionRange included = new VersionRange(SemanticVersion.Parse("1.0.0"), true, SemanticVersion.Parse("2.0.0"), false, true);
            SemanticVersion prerelease = SemanticVersion.Parse("1.5.0-alpha.1");

            Assert.False(excluded.Contains(prerelease));
            Assert.True(included.Contains(prerelease));
        }

        /// <summary>
        /// Proves that a null upper bound means the range is unbounded above.
        /// </summary>
        [Fact]
        public void Contains_Unbounded_Upper()
        {
            VersionRange range = new VersionRange(SemanticVersion.Parse("1.0.0"), true, null, false, false);

            Assert.True(range.Contains(SemanticVersion.Parse("1.0.0")));
            Assert.True(range.Contains(SemanticVersion.Parse("99.0.0")));
        }

        /// <summary>
        /// Proves that equal bounds with an exclusive side are rejected as an empty range.
        /// </summary>
        [Fact]
        public void Ctor_EqualBoundsExclusive_Throws()
        {
            ArgumentException exception = Assert.Throws<ArgumentException>(() => new VersionRange(SemanticVersion.Parse("1.0.0"), true, SemanticVersion.Parse("1.0.0"), false, false));

            Assert.Contains("empty", exception.Message, StringComparison.Ordinal);
        }

        /// <summary>
        /// Proves that equal inclusive bounds contain only that exact version.
        /// </summary>
        [Fact]
        public void Ctor_EqualBoundsInclusive_ContainsOnlyThat()
        {
            VersionRange range = new VersionRange(SemanticVersion.Parse("1.0.0"), true, SemanticVersion.Parse("1.0.0"), true, false);

            Assert.True(range.Contains(SemanticVersion.Parse("1.0.0")));
            Assert.False(range.Contains(SemanticVersion.Parse("1.0.1")));
        }

        /// <summary>
        /// Proves that an inverted range is rejected.
        /// </summary>
        [Fact]
        public void Ctor_Inverted_Throws()
        {
            ArgumentException exception = Assert.Throws<ArgumentException>(() => new VersionRange(SemanticVersion.Parse("2.0.0"), true, SemanticVersion.Parse("1.0.0"), true, false));

            Assert.Contains("inverted", exception.Message, StringComparison.Ordinal);
        }
    }
}
