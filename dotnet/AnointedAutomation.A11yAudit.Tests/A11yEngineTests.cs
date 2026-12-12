// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System.Collections.Generic;
using AnointedAutomation.A11yAudit;
using Xunit;

namespace AnointedAutomation.A11yAudit.Tests
{
    /// <summary>
    /// Covers #849 and #853: the engine. It runs the registered rules on one page or a whole site, keeps the findings in
    /// document order and never lets a site rule see an unparsed page.
    /// </summary>
    public class A11yEngineTests
    {
        /// <summary>Proves a page with two failing images gives two findings, one per element, in document order.</summary>
        [Fact]
        public void EvaluatePage_ReportsOneFindingPerElement()
        {
            IReadOnlyList<A11yFinding> findings = A11yEngine.EvaluatePage(
                "<html lang=\"en\"><head><title>t</title></head><body><main><img src=\"a.png\"><img src=\"b.png\"></main></body></html>",
                new PageContext("https://example.com/", false));

            Assert.Equal(2, CountOf(findings, "img-alt"));
            Assert.True(findings[0].line <= findings[1].line);
        }

        /// <summary>Proves the site rule runs over every page: a site where one page has a help link and another does not fails consistent-help.</summary>
        [Fact]
        public void EvaluateSite_ReportsThePageWithoutTheHelpLink()
        {
            List<(PageContext Context, string Html)> pages = new List<(PageContext, string)>
            {
                (new PageContext("https://example.com/", false), "<html lang=\"en\"><head><title>a</title></head><body><main><a href=\"/help\">Help</a></main></body></html>"),
                (new PageContext("https://example.com/about", false), "<html lang=\"en\"><head><title>b</title></head><body><main><a href=\"/\">Home</a></main></body></html>")
            };

            IReadOnlyList<A11yFinding> findings = A11yEngine.EvaluateSite(pages);

            A11yFinding finding = Assert.Single(findings);
            Assert.Equal("consistent-help", finding.RuleId);
            Assert.Equal("https://example.com/about", finding.PageUrl);
        }

        /// <summary>Proves a site with no help link on any page asks a person to look, because WCAG 3.2.6 then may not apply.</summary>
        [Fact]
        public void EvaluateSite_NoHelpOnAnyPage_NeedsReview()
        {
            List<(PageContext Context, string Html)> pages = new List<(PageContext, string)>
            {
                (new PageContext("https://example.com/", false), "<html lang=\"en\"><head><title>a</title></head><body><main><a href=\"/\">Home</a></main></body></html>"),
                (new PageContext("https://example.com/about", false), "<html lang=\"en\"><head><title>b</title></head><body><main><a href=\"/\">Home</a></main></body></html>")
            };

            IReadOnlyList<A11yFinding> findings = A11yEngine.EvaluateSite(pages);

            A11yFinding finding = Assert.Single(findings);
            Assert.Equal("consistent-help", finding.RuleId);
            Assert.Equal(A11yStatus.NeedsReview, finding.status);
        }

        /// <summary>Proves a null page entry is refused instead of read, so a caller error is not hidden.</summary>
        [Fact]
        public void EvaluateSite_NullHtml_Throws()
        {
            List<(PageContext Context, string Html)> pages = new List<(PageContext, string)>
            {
                (new PageContext("https://example.com/", false), null!)
            };

            Assert.Throws<System.ArgumentException>(() => A11yEngine.EvaluateSite(pages));
        }

        /// <summary>Counts the findings of one rule.</summary>
        /// <param name="findings">The findings to count.</param>
        /// <param name="ruleId">The rule id.</param>
        /// <returns>The count.</returns>
        private static int CountOf(IReadOnlyList<A11yFinding> findings, string ruleId)
        {
            int count = 0;
            for (int i = 0; i < findings.Count; i++)
            {
                if (string.Equals(findings[i].RuleId, ruleId, System.StringComparison.Ordinal))
                {
                    count++;
                }
            }

            return count;
        }
    }
}
