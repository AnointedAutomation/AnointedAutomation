// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System.Collections.Generic;
using Xunit;

namespace AnointedAutomation.A11yAudit.Tests
{
    /// <summary>
    /// Proves the #856 score contract: fixed impact weights, floor-at-zero per page, and integer-mean site score.
    /// </summary>
    public class A11yScoreTests
    {
        /// <summary>Proves the score floors at zero when weighted findings exceed 100.</summary>
        [Fact]
        public void PageScore_FloorsAtZero()
        {
            List<A11yFinding> findings = new List<A11yFinding>();
            for (int i = 0; i < 20; i++)
            {
                findings.Add(Finding(A11yImpact.Critical));
            }

            int score = A11yScore.PageScore(findings);

            Assert.Equal(0, score);
        }

        /// <summary>Proves a needs-review finding does not reduce the score.</summary>
        [Fact]
        public void PageScore_IgnoresNeedsReview()
        {
            List<A11yFinding> findings = new List<A11yFinding>
            {
                new A11yFinding(
                    "r1",
                    A11yStatus.NeedsReview,
                    A11yImpact.Critical,
                    "https://example.com/",
                    "html > body",
                    "<body>x</body>",
                    "Needs review.",
                    1,
                    1,
                    A11ySource.Native)
            };

            int score = A11yScore.PageScore(findings);

            Assert.Equal(100, score);
        }

        /// <summary>Proves the documented weights are applied (critical+serious+moderate+minor = 18, score 82).</summary>
        [Fact]
        public void PageScore_Weights_Applied()
        {
            List<A11yFinding> findings = new List<A11yFinding>
            {
                Finding(A11yImpact.Critical),
                Finding(A11yImpact.Serious),
                Finding(A11yImpact.Moderate),
                Finding(A11yImpact.Minor)
            };

            int score = A11yScore.PageScore(findings);

            Assert.Equal(82, score);
        }

        /// <summary>Proves the site score is the integer floor of the mean page score.</summary>
        [Fact]
        public void SiteScore_FloorOfMean()
        {
            int score = A11yScore.SiteScore(new List<int> { 100, 99, 98 });

            Assert.Equal(99, score);
        }

        /// <summary>Builds a failed finding with the given impact.</summary>
        /// <param name="impact">The impact.</param>
        /// <returns>The finding.</returns>
        private static A11yFinding Finding(A11yImpact impact)
        {
            return new A11yFinding(
                "rule-" + impact.ToString().ToLowerInvariant(),
                A11yStatus.Failed,
                impact,
                "https://example.com/",
                "html > body > img:nth-of-type(1)",
                "<img src=\"x.png\">",
                "Problem.",
                1,
                1,
                A11ySource.Native);
        }
    }
}
