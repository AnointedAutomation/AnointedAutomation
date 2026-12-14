// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using Xunit;

namespace AnointedAutomation.Agents.Terminal.Tests
{
    /// <summary>
    /// Unit tests for finding and stripping AI attribution in commit text.
    /// </summary>
    public class CommitAttributionTests
    {
        /// <summary>
        /// Proves a co-author trailer is found.
        /// </summary>
        [Fact]
        public void HasAttribution_CoAuthorTrailer_True()
        {
            Assert.True(CommitAttribution.HasAttribution("Alex\na@b.c\nFix it\n\nCo-Authored-By: Someone <x@y.z>"));
        }

        /// <summary>
        /// Proves a plain message is clean.
        /// </summary>
        [Fact]
        public void HasAttribution_PlainMessage_False()
        {
            Assert.False(CommitAttribution.HasAttribution("Alex\na@b.c\nFix the retry loop\n\nCloses #4"));
        }

        /// <summary>
        /// Proves generated and co-author lines are dropped, the body is kept and the result ends in one newline.
        /// </summary>
        [Fact]
        public void Strip_GeneratedTrailers_RemovedBodyKept()
        {
            string message = "Fix the retry loop\n\nBody line.\n\n🤖 Generated with Tool\nCo-authored-by: Bot <b@x.y>\n";

            Assert.Equal("Fix the retry loop\n\nBody line.\n", CommitAttribution.Strip(message));
        }

        /// <summary>
        /// Proves the word "generated" inside an ordinary sentence does not drop the line.
        /// </summary>
        [Fact]
        public void Strip_WordGeneratedInBody_Kept()
        {
            string message = "Regenerate lockfile\n\nThe generated code is now checked in.\nGenerated files stay out of review.";

            Assert.Equal(message + "\n", CommitAttribution.Strip(message));
        }

        /// <summary>
        /// Proves Windows line endings are handled.
        /// </summary>
        [Fact]
        public void Strip_CarriageReturns_Removed()
        {
            Assert.Equal("Fix\n", CommitAttribution.Strip("Fix\r\nCo-authored-by: Bot <b@x.y>\r\n"));
        }
    }
}
