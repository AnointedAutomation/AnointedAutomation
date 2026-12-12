// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using AnointedAutomation.A11yAudit;
using AnointedAutomation.A11yAudit.Html;
using AnointedAutomation.A11yAudit.Rules;
using Xunit;

namespace AnointedAutomation.A11yAudit.Tests
{
    /// <summary>Covers the heading rules of #853: a level may step down by one only.</summary>
    public class HeadingOrderRuleTests
    {
        /// <summary>Proves an h4 straight after an h2 is a skipped level, and an h3 after an h2 is not.</summary>
        [Fact]
        public void H2ToH4_Fails_And_H2ToH3_Passes()
        {
            IReadOnlyList<A11yFinding> skipped = Evaluate("<main><h1>One</h1><h2>Two</h2><h4>Four</h4></main>");
            IReadOnlyList<A11yFinding> stepped = Evaluate("<main><h1>One</h1><h2>Two</h2><h3>Three</h3></main>");

            A11yFinding finding = Assert.Single(skipped);
            Assert.Contains("skips a level", finding.Message);
            Assert.Empty(stepped);
        }

        /// <summary>Runs only the heading-order rule on one page.</summary>
        /// <param name="body">The body HTML.</param>
        /// <returns>The findings of the rule.</returns>
        private static IReadOnlyList<A11yFinding> Evaluate(string body)
        {
            HtmlDocument document = HtmlDocument.Parse(
                "<html lang=\"en\"><head><title>t</title></head><body>" + body + "</body></html>");
            return new HeadingOrderRule().Evaluate(document, new PageContext("https://example.com/", false));
        }
    }

    /// <summary>Covers the target size rule of #853: only an inline pixel size can fail.</summary>
    public class TargetSizeRuleTests
    {
        /// <summary>Proves an inline width of 20 pixels fails WCAG 2.5.8.</summary>
        [Fact]
        public void InlineWidth20px_Fails()
        {
            IReadOnlyList<A11yFinding> findings = Evaluate("<a href=\"/a\" style=\"width:20px;height:30px\">A</a>");

            A11yFinding finding = Assert.Single(findings);
            Assert.Equal(A11yStatus.Failed, finding.status);
            Assert.Contains("20 pixels wide", finding.Message);
        }

        /// <summary>Proves an inline size in em cannot be measured, so the rule asks a person instead of failing.</summary>
        [Fact]
        public void InlineWidth2em_NeedsReview()
        {
            IReadOnlyList<A11yFinding> findings = Evaluate("<a href=\"/a\" style=\"width:2em\">A</a>");

            A11yFinding finding = Assert.Single(findings);
            Assert.Equal(A11yStatus.NeedsReview, finding.status);
        }

        /// <summary>Runs only the target-size rule on one link.</summary>
        /// <param name="body">The body HTML.</param>
        /// <returns>The findings of the rule.</returns>
        private static IReadOnlyList<A11yFinding> Evaluate(string body)
        {
            HtmlDocument document = HtmlDocument.Parse(
                "<html lang=\"en\"><head><title>t</title></head><body><main>" + body + "</main></body></html>");
            return new TargetSizeRule().Evaluate(document, new PageContext("https://example.com/", false));
        }
    }

    /// <summary>Covers the viewport rule of #853: a maximum scale below 2 stops a person zooming.</summary>
    public class MetaViewportRuleTests
    {
        /// <summary>Proves maximum-scale=1 fails WCAG 1.4.4 with the critical impact.</summary>
        [Fact]
        public void MaximumScale1_Fails()
        {
            HtmlDocument document = HtmlDocument.Parse(
                "<html lang=\"en\"><head><meta name=\"viewport\" content=\"width=device-width, maximum-scale=1\">"
                + "<title>t</title></head><body><main>x</main></body></html>");

            IReadOnlyList<A11yFinding> findings = new MetaViewportRule().Evaluate(
                document,
                new PageContext("https://example.com/", false));

            A11yFinding finding = Assert.Single(findings);
            Assert.Equal(A11yImpact.Critical, finding.impact);
        }
    }

    /// <summary>Covers the authentication rule of #853: a password field must let a password manager fill it.</summary>
    public class AccessibleAuthenticationRuleTests
    {
        /// <summary>Proves autocomplete="off" on a password field fails WCAG 3.3.8, and no token only asks a person.</summary>
        [Fact]
        public void PasswordAutocompleteOff_Fails()
        {
            HtmlDocument offDocument = HtmlDocument.Parse(
                "<html lang=\"en\"><head><title>t</title></head><body><main>"
                + "<label for=\"p\">Password</label><input id=\"p\" type=\"password\" autocomplete=\"off\">"
                + "</main></body></html>");
            HtmlDocument missingDocument = HtmlDocument.Parse(
                "<html lang=\"en\"><head><title>t</title></head><body><main>"
                + "<label for=\"p\">Password</label><input id=\"p\" type=\"password\">"
                + "</main></body></html>");

            AccessibleAuthenticationRule rule = new AccessibleAuthenticationRule();
            A11yFinding blocked = Assert.Single(rule.Evaluate(offDocument, new PageContext("https://example.com/", false)));
            A11yFinding missing = Assert.Single(rule.Evaluate(missingDocument, new PageContext("https://example.com/", false)));

            Assert.Equal(A11yStatus.Failed, blocked.status);
            Assert.Equal(A11yStatus.NeedsReview, missing.status);
        }
    }

    /// <summary>Covers the site rule of #853: help on one page must be on the others.</summary>
    public class ConsistentHelpRuleTests
    {
        /// <summary>Proves a page without the help link another page offers is a failure on that page.</summary>
        [Fact]
        public void OnePageMissingHelp_FailsThatPage()
        {
            List<(PageContext Context, HtmlDocument Document)> pages = new List<(PageContext, HtmlDocument)>
            {
                (new PageContext("https://example.com/", false), Parse("<a href=\"/help\">Help</a>")),
                (new PageContext("https://example.com/about", false), Parse("<a href=\"/\">Home</a>"))
            };

            IReadOnlyList<A11yFinding> findings = new ConsistentHelpSiteRule().Evaluate(pages.AsReadOnly());

            A11yFinding finding = Assert.Single(findings);
            Assert.Equal(A11yStatus.Failed, finding.status);
            Assert.Equal("https://example.com/about", finding.PageUrl);
        }

        /// <summary>Proves a site of one page cannot show a consistent help link, so the rule asks a person.</summary>
        [Fact]
        public void SinglePage_NeedsReview()
        {
            List<(PageContext Context, HtmlDocument Document)> pages = new List<(PageContext, HtmlDocument)>
            {
                (new PageContext("https://example.com/", false), Parse("<a href=\"/help\">Help</a>"))
            };

            IReadOnlyList<A11yFinding> findings = new ConsistentHelpSiteRule().Evaluate(pages.AsReadOnly());

            A11yFinding finding = Assert.Single(findings);
            Assert.Equal(A11yStatus.NeedsReview, finding.status);
        }

        /// <summary>Parses a page with one link.</summary>
        /// <param name="link">The link HTML.</param>
        /// <returns>The parsed page.</returns>
        private static HtmlDocument Parse(string link)
        {
            return HtmlDocument.Parse(
                "<html lang=\"en\"><head><title>t</title></head><body><main><h1>x</h1>" + link + "</main></body></html>");
        }
    }

    /// <summary>Covers the fixture rule of #853: a rule that only asks a person still proves itself on its fail page.</summary>
    public class RuleFixtureTests
    {
        /// <summary>The rules that report needs review only, never a failure.</summary>
        private static readonly string[] ReviewOnlyIds = new string[]
        {
            "region", "table-caption", "link-in-text-block", "redundant-entry", "focus-not-obscured", "dragging-movements"
        };

        /// <summary>
        /// Proves each needs-review rule reports at least one review finding on its fail page, so the fail half of those
        /// fixtures is real and not an empty page.
        /// </summary>
        [Fact]
        public void NeedsReviewRule_FailFixture_AtLeastOneNeedsReview()
        {
            string fixtures = Path.Combine(AppContext.BaseDirectory, "fixtures", "rules");

            for (int i = 0; i < ReviewOnlyIds.Length; i++)
            {
                string ruleId = ReviewOnlyIds[i];
                string html = File.ReadAllText(Path.Combine(fixtures, ruleId, "fail.html"), Encoding.UTF8);
                IReadOnlyList<A11yFinding> findings = A11yEngine.EvaluatePage(
                    html,
                    new PageContext("https://example.org/rules/" + ruleId + "/fail", false));

                int reviews = 0;
                for (int f = 0; f < findings.Count; f++)
                {
                    if (string.Equals(findings[f].RuleId, ruleId, StringComparison.Ordinal)
                        && findings[f].status == A11yStatus.NeedsReview)
                    {
                        reviews++;
                    }
                }

                Assert.True(reviews >= 1, "The rule '" + ruleId + "' reported no needs-review finding on its fail page.");
            }
        }
    }
}
