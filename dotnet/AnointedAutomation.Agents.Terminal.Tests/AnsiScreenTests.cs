// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using Xunit;

namespace AnointedAutomation.Agents.Terminal.Tests
{
    /// <summary>
    /// Unit tests for the screen helpers.
    /// </summary>
    public class AnsiScreenTests
    {
        /// <summary>
        /// Proves colour (CSI) and title (OSC, BEL and ST ended) sequences are removed and the text stays.
        /// </summary>
        [Fact]
        public void StripAnsi_ColorAndOscSequences_Removed()
        {
            string screen = "\u001b]0;my title\u0007\u001b[31mred\u001b[0m plain \u001b]8;;http://x\u001b\\link\u001b[1;38;5;208m!";

            Assert.Equal("red plain link!", AnsiScreen.StripAnsi(screen));
        }

        /// <summary>
        /// Proves the last characters are returned and trailing blank lines do not count.
        /// </summary>
        [Fact]
        public void Tail_LongScreen_ReturnsLastChars()
        {
            string screen = "0123456789\nabcdef\n   \n\n";

            Assert.Equal("cdef", AnsiScreen.Tail(screen, 4));
            Assert.Equal("0123456789\nabcdef", AnsiScreen.Tail(screen, 100));
            Assert.Equal(string.Empty, AnsiScreen.Tail(screen, 0));
        }

        /// <summary>
        /// Proves a negative length is refused.
        /// </summary>
        [Fact]
        public void Tail_NegativeLength_Throws()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => AnsiScreen.Tail("abc", -1));
        }

        /// <summary>
        /// Proves a token after a known prefix is replaced and the rest of the line is kept.
        /// </summary>
        [Fact]
        public void Redact_GhpToken_Replaced()
        {
            string redacted = AnsiScreen.Redact("x ghp_abc123 y", new[] { "ghp_", "github_pat_" });

            Assert.Equal("x ghp_[REDACTED] y", redacted);
        }

        /// <summary>
        /// Proves every prefix is handled and redacting twice changes nothing more.
        /// </summary>
        [Fact]
        public void Redact_TwoPrefixesAndRepeat_StaysRedacted()
        {
            string[] prefixes = { "ghp_", "github_pat_" };
            string once = AnsiScreen.Redact("a github_pat_11AB_cd b ghp_Zz9", prefixes);

            Assert.Equal("a github_pat_[REDACTED] b ghp_[REDACTED]", once);
            Assert.Equal(once, AnsiScreen.Redact(once, prefixes));
        }

        /// <summary>
        /// Proves an empty prefix is refused instead of redacting everything.
        /// </summary>
        [Fact]
        public void Redact_EmptyPrefix_Throws()
        {
            Assert.Throws<ArgumentException>(() => AnsiScreen.Redact("text", new[] { string.Empty }));
        }
    }
}
