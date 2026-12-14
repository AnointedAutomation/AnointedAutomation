// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using Xunit;

namespace AnointedAutomation.Agents.Terminal.Tests
{
    /// <summary>
    /// Unit tests for reading the cloud reviewer's verdict.
    /// </summary>
    public class ReviewVerdictParserTests
    {
        private const string Head = "0123456789abcdef0123456789abcdef01234567";

        /// <summary>
        /// Proves an approving review with a sha marker is read as approved.
        /// </summary>
        [Fact]
        public void Parse_ApprovedBody_ReturnsApproved()
        {
            string body = "✅ Claude review: approved\n\nok\n<!-- claude-review sha=" + Head + " -->";

            ReviewVerdict? verdict = ReviewVerdictParser.Parse(body);

            Assert.NotNull(verdict);
            Assert.Equal(ReviewVerdictKind.Approved, verdict!.Kind);
            Assert.Equal(Head, verdict.Sha);
            Assert.Equal(body, verdict.Body);
        }

        /// <summary>
        /// Proves a review that asks for changes is read as changes requested, even after leading blank lines.
        /// </summary>
        [Fact]
        public void Parse_ChangesRequestedBody_ReturnsChangesRequested()
        {
            string body = "\n\n❌ Claude review: changes requested\n- fix\n<!-- claude-review sha=" + Head + " -->";

            ReviewVerdict? verdict = ReviewVerdictParser.Parse(body);

            Assert.NotNull(verdict);
            Assert.Equal(ReviewVerdictKind.ChangesRequested, verdict!.Kind);
        }

        /// <summary>
        /// Proves a review without a sha marker is never taken as a verdict.
        /// </summary>
        [Fact]
        public void Parse_NoShaMarker_ReturnsNull()
        {
            Assert.Null(ReviewVerdictParser.Parse("✅ Claude review: approved"));
        }

        /// <summary>
        /// Proves an author reply that quotes a verdict on a later line is not a verdict.
        /// </summary>
        [Fact]
        public void Parse_AuthorReplyQuotingVerdictLaterLine_ReturnsNull()
        {
            string body = "Fixed in the latest push. sha=" + Head + "\n> Claude review: approved";

            Assert.Null(ReviewVerdictParser.Parse(body));
        }

        /// <summary>
        /// Proves a sha too short to name a commit is not a marker.
        /// </summary>
        [Fact]
        public void Parse_ShortSha_ReturnsNull()
        {
            Assert.Null(ReviewVerdictParser.Parse("✅ Claude review: approved\nsha=abc12"));
        }

        /// <summary>
        /// Proves a verdict for an older commit is not taken for the current head.
        /// </summary>
        [Fact]
        public void LatestForHead_OldShaApproved_ReturnsNull()
        {
            string[] bodies = { "✅ Claude review: approved\n<!-- claude-review sha=1111111 -->" };

            Assert.Null(ReviewVerdictParser.LatestForHead(bodies, Head));
        }

        /// <summary>
        /// Proves the newest verdict on the head wins, even when it names a shortened sha.
        /// </summary>
        [Fact]
        public void LatestForHead_NewestMatchingWins()
        {
            string[] bodies =
            {
                "❌ Claude review: changes requested\n<!-- claude-review sha=" + Head + " -->",
                "✅ Claude review: approved\n<!-- claude-review sha=" + Head.Substring(0, 8) + " -->",
                "✅ Claude review: approved\n<!-- claude-review sha=2222222 -->"
            };

            ReviewVerdict? verdict = ReviewVerdictParser.LatestForHead(bodies, Head);

            Assert.NotNull(verdict);
            Assert.Equal(ReviewVerdictKind.Approved, verdict!.Kind);
            Assert.Equal(Head.Substring(0, 8), verdict.Sha);
        }

        /// <summary>
        /// Proves null arguments are refused.
        /// </summary>
        [Fact]
        public void Parse_Null_Throws()
        {
            Assert.Throws<ArgumentNullException>(() => ReviewVerdictParser.Parse(null!));
            Assert.Throws<ArgumentNullException>(() => ReviewVerdictParser.LatestForHead(null!, Head));
            Assert.Throws<ArgumentNullException>(() => ReviewVerdictParser.LatestForHead(new string[0], null!));
        }
    }
}
