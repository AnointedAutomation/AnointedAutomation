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
}
