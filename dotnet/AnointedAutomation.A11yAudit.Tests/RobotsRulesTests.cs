// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using AnointedAutomation.A11yAudit.Crawl;
using Xunit;

namespace AnointedAutomation.A11yAudit.Tests
{
    /// <summary>
    /// Covers #851: the robots.txt matcher follows RFC 9309, so a site that names our crawler, a more specific path or a
    /// wildcard is obeyed exactly, and a crawl never reads a page the owner kept out.
    /// </summary>
    public class RobotsRulesTests
    {
        /// <summary>Proves the longest matching path wins, so a site can allow one path back inside a closed folder.</summary>
        [Fact]
        public void IsAllowed_LongestMatchWins()
        {
            RobotsRules rules = RobotsRules.Parse(
                "User-agent: *\nDisallow: /private\nAllow: /private/open\n",
                RobotsRules.DefaultAgentToken);

            Assert.False(rules.IsAllowed("/private/secret"));
            Assert.True(rules.IsAllowed("/private/open"));
        }

        /// <summary>Proves an Allow wins a tie with a Disallow of the same length, as RFC 9309 says.</summary>
        [Fact]
        public void IsAllowed_AllowWinsTie()
        {
            RobotsRules rules = RobotsRules.Parse(
                "User-agent: *\nDisallow: /same\nAllow: /same\n",
                RobotsRules.DefaultAgentToken);

            Assert.True(rules.IsAllowed("/same"));
        }

        /// <summary>Proves the asterisk and the dollar sign match as RFC 9309 defines them, and no further.</summary>
        [Fact]
        public void IsAllowed_WildcardAndDollar()
        {
            RobotsRules rules = RobotsRules.Parse(
                "User-agent: *\nDisallow: /*.pdf$\n",
                RobotsRules.DefaultAgentToken);

            Assert.False(rules.IsAllowed("/guide.pdf"));
            Assert.True(rules.IsAllowed("/guide.pdf?v=2"));
            Assert.True(rules.IsAllowed("/guide.pdf.html"));
        }

        /// <summary>Proves a group that names our crawler beats the star group, so a site can talk to us directly.</summary>
        [Fact]
        public void Parse_SpecificAgentGroupBeatsStar()
        {
            RobotsRules rules = RobotsRules.Parse(
                "User-agent: *\nDisallow: /\n\nUser-agent: anointed-a11y-audit\nAllow: /\n",
                RobotsRules.DefaultAgentToken);

            Assert.True(rules.IsAllowed("/anything"));
        }
    }
}
