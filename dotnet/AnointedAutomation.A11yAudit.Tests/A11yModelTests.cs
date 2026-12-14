// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using AnointedAutomation.A11yAudit;
using Xunit;

namespace AnointedAutomation.A11yAudit.Tests
{
    /// <summary>
    /// Covers #849: the rule and finding model. Every test proves one validation rule, so a rule issue cannot register a
    /// rule without its WCAG criterion or report a snippet that injects markup into a report.
    /// </summary>
    public class A11yModelTests
    {
        /// <summary>The W3C Understanding prefix a rule's help URL must use.</summary>
        private const string HelpUrl = "https://www.w3.org/WAI/WCAG22/Understanding/non-text-content";

        /// <summary>Builds one failed finding at a source line and column, for the ordering tests.</summary>
        /// <param name="ruleId">The rule id of the finding.</param>
        /// <param name="line">The 1-based source line.</param>
        /// <param name="column">The 1-based source column.</param>
        /// <returns>The finding.</returns>
        private static A11yFinding Finding(string ruleId, int line, int column)
        {
            return new A11yFinding(
                ruleId,
                A11yStatus.Failed,
                A11yImpact.Serious,
                "https://example.com/",
                "html > body > img:nth-of-type(1)",
                "<img src=\"x\">",
                "Give the image a short alt text.",
                line,
                column,
                A11ySource.Native);
        }

        /// <summary>Proves a success criterion that is not <c>major.minor.sub</c> is refused.</summary>
        [Fact]
        public void A11yRule_BadCriterion_Throws()
        {
            Assert.Throws<ArgumentException>(() => new A11yRule(
                "img-alt",
                new string[] { "1.1" },
                A11yLevel.A,
                A11yImpact.Serious,
                "Give the image a short alt text.",
                HelpUrl));
        }

        /// <summary>Proves a long snippet is HTML-escaped and cut to 200 characters, so a report cannot carry raw markup.</summary>
        [Fact]
        public void A11yFinding_LongSnippet_EscapedAndCutTo200()
        {
            string snippet = "<b>" + new string('x', 497);

            A11yFinding finding = new A11yFinding(
                "img-alt",
                A11yStatus.Failed,
                A11yImpact.Serious,
                "https://example.com/",
                "html > body > img:nth-of-type(1)",
                snippet,
                "Give the image a short alt text.",
                1,
                1,
                A11ySource.Native);

            Assert.Equal(200, finding.Snippet.Length);
            Assert.DoesNotContain("<", finding.Snippet, StringComparison.Ordinal);
        }

        /// <summary>
        /// Proves a page result sorts the findings it is given into document order, then rule id ordinal, so a caller
        /// that appends findings in rule order still gets the order the kit promises.
        /// </summary>
        [Fact]
        public void A11yPageResult_UnsortedFindings_SortedByLineThenColumnThenRuleId()
        {
            A11yFinding late = Finding("img-alt", 5, 1);
            A11yFinding sameLineLaterId = Finding("label-for", 2, 4);
            A11yFinding sameLineEarlierId = Finding("color-contrast", 2, 4);
            A11yFinding firstColumn = Finding("color-contrast", 2, 1);

            A11yPageResult page = new A11yPageResult(
                "https://example.com/",
                "https://example.com/",
                200,
                "text/html",
                10,
                false,
                null,
                new A11yFinding[] { late, sameLineLaterId, firstColumn, sameLineEarlierId });

            Assert.Equal(4, page.Findings.Count);
            Assert.Equal("color-contrast", page.Findings[0].RuleId);
            Assert.Equal(1, page.Findings[0].column);
            Assert.Equal("color-contrast", page.Findings[1].RuleId);
            Assert.Equal(4, page.Findings[1].column);
            Assert.Equal("label-for", page.Findings[2].RuleId);
            Assert.Equal("img-alt", page.Findings[3].RuleId);
        }

        /// <summary>Proves a finding without an impact is refused, so a report never lists an undetermined severity.</summary>
        [Fact]
        public void A11yFinding_NoneImpact_Throws()
        {
            Assert.Throws<ArgumentException>(() => new A11yFinding(
                "img-alt",
                A11yStatus.Failed,
                A11yImpact.None,
                "https://example.com/",
                "html > body > img:nth-of-type(1)",
                "<img src=\"x\">",
                "Give the image a short alt text.",
                1,
                1,
                A11ySource.Native));
        }
    }
}
