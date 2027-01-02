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
}
