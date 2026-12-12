// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using AnointedAutomation.A11yAudit;
using Xunit;

namespace AnointedAutomation.A11yAudit.Tests
{
    /// <summary>Covers #856: the weighted score of a page and of a site, which is what <c>--fail-under</c> compares.</summary>
    public class A11yScoreTests
    {
        /// <summary>Proves one finding of each impact weighs 10, 5, 2 and 1, so a page with all four scores 82.</summary>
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

            Assert.Equal(10, A11yScore.Weight(A11yImpact.Critical));
            Assert.Equal(5, A11yScore.Weight(A11yImpact.Serious));
            Assert.Equal(2, A11yScore.Weight(A11yImpact.Moderate));
            Assert.Equal(1, A11yScore.Weight(A11yImpact.Minor));
            Assert.Equal(82, A11yScore.PageScore(findings));
        }

        /// <summary>Proves a page with more weight than 100 scores 0, so a broken page never scores below zero.</summary>
        [Fact]
        public void PageScore_FloorsAtZero()
        {
            List<A11yFinding> findings = new List<A11yFinding>();
            for (int i = 0; i < 11; i++)
            {
                findings.Add(Finding(A11yImpact.Critical));
            }

            Assert.Equal(0, A11yScore.PageScore(findings));
        }

        /// <summary>Proves a page with no finding scores 100, and a finding that needs review does not move the score.</summary>
        [Fact]
        public void PageScore_IgnoresNeedsReview()
        {
            A11yFinding review = new A11yFinding(
                "target-size",
                A11yStatus.NeedsReview,
                A11yImpact.Serious,
                "https://example.com/",
                "html > body > a",
                "<a href=\"/x\">X</a>",
                "Check that every link is at least 24 by 24 CSS pixels.",
                2,
                1,
                A11ySource.Native);

            Assert.Equal(100, A11yScore.PageScore(Array.Empty<A11yFinding>()));
            Assert.Equal(100, A11yScore.PageScore(new[] { review }));
        }

        /// <summary>Proves a site scores the whole-number mean of its pages, so 91 and 86 score 88 and not 89.</summary>
        [Fact]
        public void SiteScore_FloorOfMean()
        {
            Assert.Equal(88, A11yScore.SiteScore(new[] { 91, 86 }));
            Assert.Equal(100, A11yScore.SiteScore(new[] { 100 }));
        }

        /// <summary>Proves a score with no page is refused, because a mean of no page cannot exist.</summary>
        [Fact]
        public void SiteScore_WithoutAPage_Throws()
        {
            Assert.Throws<ArgumentException>(() => A11yScore.SiteScore(Array.Empty<int>()));
        }

        /// <summary>Proves the undetermined impact is refused instead of scored, so a missing value cannot pass.</summary>
        [Fact]
        public void Weight_None_Throws()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => A11yScore.Weight(A11yImpact.None));
        }

        /// <summary>Builds a failed finding of one impact.</summary>
        /// <param name="impact">The impact.</param>
        /// <returns>The finding.</returns>
        private static A11yFinding Finding(A11yImpact impact)
        {
            return new A11yFinding(
                "img-alt",
                A11yStatus.Failed,
                impact,
                "https://example.com/",
                "html > body > img:nth-of-type(1)",
                "<img src=\"a.png\">",
                "This image has no alt text.",
                2,
                1,
                A11ySource.Native);
        }
    }
}
