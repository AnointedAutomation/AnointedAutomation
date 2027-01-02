// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using AnointedAutomation.A11yAudit.Html;

namespace AnointedAutomation.A11yAudit.Rules
{
    /// <summary>WCAG 1.3.1: the headings must step down one level at a time, so the outline reads in order.</summary>
    internal sealed class HeadingOrderRule : PageRuleBase
    {
        /// <summary>Creates the rule.</summary>
        internal HeadingOrderRule()
            : base(
                "heading-order",
                new[] { "1.3.1" },
                A11yLevel.A,
                A11yImpact.Moderate,
                "Do not skip a heading level; a page that goes from h2 to h4 should use h3.",
                "https://www.w3.org/WAI/WCAG22/Understanding/info-and-relationships")
        {
        }

        /// <summary>Reports every heading that is more than one level below the heading before it.</summary>
        /// <param name="document">The parsed page.</param>
        /// <param name="context">The page being audited.</param>
        /// <returns>One finding per skipped level.</returns>
        public override IReadOnlyList<A11yFinding> Evaluate(HtmlDocument document, PageContext context)
        {
            List<A11yFinding> findings = new List<A11yFinding>();
            int previous = 0;
            for (int i = 0; i < document.AllElements.Count; i++)
            {
                HtmlElement element = document.AllElements[i];
                int level = RuleSupport.HeadingLevel(element);
                if (level == 0 || RuleSupport.IsHidden(element))
                {
                    continue;
                }
                if (previous > 0 && level > previous + 1)
                {
                    findings.Add(RuleSupport.Failed(
                        Rule,
                        document,
                        context,
                        element,
                        "This h" + level + " comes after an h" + previous
                        + ", so it skips a level. Use h" + (previous + 1) + " instead, or move the heading."));
                }
                previous = level;
            }

            return findings;
        }
    }
}
