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
}
