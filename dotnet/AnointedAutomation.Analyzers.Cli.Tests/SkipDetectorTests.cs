// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using Xunit;

namespace AnointedAutomation.Analyzers.Cli.Tests
{
    /// <summary>
    /// Covers the skip and retry detectors: a file with a skip fails the no-skip check, the same file
    /// without a skip does not, and retry loops are forbidden too.
    /// </summary>
    public class SkipDetectorTests
    {
        /// <summary>
        /// Proves a clean source has no skip and no retry loop.
        /// </summary>
        [Fact]
        public void IsForbidden_CleanSource_IsAllowed()
        {
            string source = "public class Sample\n{\n    [Fact]\n    public void Go() { }\n}\n";

            Assert.False(SkipDetector.IsSkip(source));
            Assert.False(SkipDetector.IsRetryLoop(source));
            Assert.False(SkipDetector.IsForbidden(source));
        }

        /// <summary>
        /// Proves the same file without the skip is not forbidden, so only the file with a skip fails.
        /// </summary>
        [Fact]
        public void IsForbidden_SameFileWithoutSkip_IsAllowed()
        {
            string source = "public class Sample\n{\n    [Fact]\n    public void Go() { }\n}\n";

            Assert.False(SkipDetector.IsSkip(source));
            Assert.False(SkipDetector.IsForbidden(source));
        }

        /// <summary>
        /// Proves a source with a skipped fact is forbidden, so a file with a skip fails only the first.
        /// </summary>
        [Fact]
        public void IsForbidden_SkippedFact_IsForbidden()
        {
            string source = "public class Sample\n{\n    [Fact(Skip = \"not today\")]\n    public void Go() { }\n}\n";

            Assert.True(SkipDetector.IsSkip(source));
            Assert.True(SkipDetector.IsForbidden(source));
        }

        /// <summary>
        /// Proves each retry marker is detected: the retry attributes and a rerun of the whole body.
        /// </summary>
        [Theory]
        [InlineData("[Retry]")]
        [InlineData("[RetryFact]")]
        [InlineData("[Repeat(3)]")]
        [InlineData("public class Sample { [Fact] public void Go() { while (true) { } } }")]
        public void IsRetryLoop_DetectsEachRetryMarker(string marker)
        {
            Assert.True(SkipDetector.IsRetryLoop(marker));
        }

        /// <summary>
        /// Proves each skip marker is detected: a skipped theory, an ignore and a skip with a reason.
        /// </summary>
        [Theory]
        [InlineData("[Theory(Skip = \"no\")]")]
        [InlineData("[Ignore]")]
        [InlineData("[Ignore(\"busy\")]")]
        [InlineData("Skip.If")]
        public void IsSkip_DetectsEachSkipMarker(string marker)
        {
            Assert.True(SkipDetector.IsSkip(marker));
        }

        /// <summary>
        /// Proves a null source fails with a clear error instead of a sweep of the whole repository.
        /// </summary>
        [Fact]
        public void IsSkip_NullSource_Throws()
        {
            Assert.Throws<ArgumentNullException>(() => SkipDetector.IsSkip(null!));
        }
    }
}