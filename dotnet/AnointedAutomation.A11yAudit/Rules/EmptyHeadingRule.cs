// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using AnointedAutomation.A11yAudit.Html;

namespace AnointedAutomation.A11yAudit.Rules
{

    /// <summary>WCAG 1.3.1: an empty heading says nothing and confuses the outline, so it fails.</summary>
    internal sealed class EmptyHeadingRule : PageRuleBase
    {
        /// <summary>Creates the rule.</summary>
        internal EmptyHeadingRule()
            : base(
                "empty-heading",
                new[] { "1.3.1", "2.4.6" },
                A11yLevel.AA,
                A11yImpact.Minor,
                "Remove the empty heading, or put text in it.",
                "https://www.w3.org/WAI/WCAG22/Understanding/info-and-relationships")
        {
        }

        /// <summary>Reports every heading with no text.</summary>
        /// <param name="document">The parsed page.</param>
        /// <param name="context">The page being audited.</param>
        /// <returns>One finding per empty heading.</returns>
        public override IReadOnlyList<A11yFinding> Evaluate(HtmlDocument document, PageContext context)
        {
            List<A11yFinding> findings = new List<A11yFinding>();
            for (int i = 0; i < document.AllElements.Count; i++)
            {
                HtmlElement element = document.AllElements[i];
                if (RuleSupport.HeadingLevel(element) == 0 || RuleSupport.IsHidden(element))
                {
                    continue;
                }
                if (AccessibleName.Compute(document, element).Name.Length > 0)
                {
                    continue;
                }

                findings.Add(RuleSupport.Failed(
                    Rule,
                    document,
                    context,
                    element,
                    "This heading has no text, so a screen reader announces an empty heading. Remove it or add text."));
            }

            return findings;
        }
    }
}
