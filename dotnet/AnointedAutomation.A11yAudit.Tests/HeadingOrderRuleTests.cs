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
}
