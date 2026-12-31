// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using AnointedAutomation.Versioning;
using Xunit;

namespace AnointedAutomation.Versioning.Tests
{
    /// <summary>
    /// Unit tests for strict SemVer 2.0.0 parsing, precedence, identity, and formatting.
    /// </summary>
    public class SemanticVersionTests
    {
        /// <summary>
        /// Proves that build metadata is ignored for precedence but kept for identity.
        /// </summary>
        [Fact]
        public void Build_IgnoredForPrecedence_KeptForEquality()
        {
            SemanticVersion buildA = SemanticVersion.Parse("1.0.0+a");
            SemanticVersion buildB = SemanticVersion.Parse("1.0.0+b");

            Assert.Equal(0, buildA.CompareTo(buildB));
            Assert.False(buildA.Equals(buildB));
            Assert.True(buildA != buildB);
            Assert.NotEqual(buildA.GetHashCode(), buildB.GetHashCode());
        }

        /// <summary>
        /// Proves that comparison operators never throw and sort null before any version, matching IComparable.
        /// </summary>
        [Fact]
        public void Comparison_Operators_Null_SortsFirst()
        {
            SemanticVersion version = SemanticVersion.Parse("1.0.0");
            SemanticVersion? nullVersion = null;

            Assert.True(version > nullVersion);
            Assert.True(version >= nullVersion);
            Assert.True(nullVersion < version);
            Assert.True(nullVersion <= version);
            Assert.False(nullVersion > version);
            Assert.False(nullVersion >= version);
            Assert.False(version < nullVersion);
            Assert.False(version <= nullVersion);
            Assert.True(version.CompareTo(nullVersion) > 0);
        }

        /// <summary>
        /// Proves that a full version with prerelease and build metadata is parsed into all of its parts.
        /// </summary>
        [Fact]
        public void Parse_Full_AllParts()
        {
            SemanticVersion version = SemanticVersion.Parse("1.2.3-alpha.1+build.5");

            Assert.Equal((ulong)1, version.Major);
            Assert.Equal((ulong)2, version.Minor);
            Assert.Equal((ulong)3, version.Patch);
            Assert.Equal(new List<string> { "alpha", "1" }, version.Prerelease);
            Assert.Equal(new List<string> { "build", "5" }, version.Build);
            Assert.True(version.IsPrerelease);
        }

        /// <summary>
        /// Proves that invalid version text is rejected with a FormatException that names the position and reason.
        /// </summary>
        /// <param name="text">The invalid version text.</param>
        [Theory]
        [InlineData("01.0.0")]
        [InlineData("1.01.0")]
        [InlineData("1.0.0-01")]
        [InlineData("v1.0.0")]
        [InlineData("1.0")]
        [InlineData("1.0.0-")]
        [InlineData("1.0.0+")]
        [InlineData("1.0.0-a..b")]
        [InlineData(" 1.0.0")]
        [InlineData("1.0.0-a_b")]
        [InlineData("18446744073709551616.0.0")]
        public void Parse_Invalid_Throws(string text)
        {
            FormatException exception = Assert.Throws<FormatException>(() => SemanticVersion.Parse(text));

            Assert.Contains("position", exception.Message, StringComparison.Ordinal);
        }

        /// <summary>
        /// Proves that an alphanumeric prerelease identifier may start with zero, because it is not numeric.
        /// </summary>
        [Fact]
        public void Parse_LeadingZeroAlphanumericPrerelease_Allowed()
        {
            SemanticVersion version = SemanticVersion.Parse("1.0.0-0a");

            Assert.Equal(new List<string> { "0a" }, version.Prerelease);
        }

        /// <summary>
        /// Proves that numeric prerelease identifiers compare numerically and rank below alphanumeric identifiers.
        /// </summary>
        [Fact]
        public void Precedence_NumericBeforeLexical()
        {
            SemanticVersion two = SemanticVersion.Parse("1.0.0-2");
            SemanticVersion ten = SemanticVersion.Parse("1.0.0-10");
            SemanticVersion alpha = SemanticVersion.Parse("1.0.0-a");

            Assert.True(two < ten);
            Assert.True(ten < alpha);
        }

        /// <summary>
        /// Proves that precedence follows the SemVer 2.0.0 example ordering.
        /// </summary>
        [Fact]
        public void Precedence_SpecExample_Ordered()
        {
            List<SemanticVersion> versions = new List<SemanticVersion>
            {
                SemanticVersion.Parse("1.0.0-alpha"),
                SemanticVersion.Parse("1.0.0-alpha.1"),
                SemanticVersion.Parse("1.0.0-alpha.beta"),
                SemanticVersion.Parse("1.0.0-beta"),
                SemanticVersion.Parse("1.0.0-beta.2"),
                SemanticVersion.Parse("1.0.0-beta.11"),
                SemanticVersion.Parse("1.0.0-rc.1"),
                SemanticVersion.Parse("1.0.0")
            };

            for (int index = 0; index < versions.Count - 1; index++)
            {
                Assert.True(versions[index].CompareTo(versions[index + 1]) < 0, "Expected " + versions[index].ToString() + " < " + versions[index + 1].ToString() + ".");
                Assert.True(versions[index] < versions[index + 1], "Expected operator < for " + versions[index].ToString() + " < " + versions[index + 1].ToString() + ".");
            }
        }

        /// <summary>
        /// Proves that TryParse reports invalid input as false without throwing.
        /// </summary>
        [Fact]
        public void TryParse_Invalid_ReturnsFalse()
        {
            SemanticVersion? version;
            bool parsed = SemanticVersion.TryParse("1.0.0-01", out version);

            Assert.False(parsed);
            Assert.Null(version);
        }
    }
}