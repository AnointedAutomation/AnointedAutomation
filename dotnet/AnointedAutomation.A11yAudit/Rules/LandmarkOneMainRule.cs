// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using AnointedAutomation.A11yAudit.Html;

namespace AnointedAutomation.A11yAudit.Rules
{

    /// <summary>WCAG 1.3.1: the page needs exactly one main landmark, so a screen reader can jump to the content.</summary>
    internal sealed class LandmarkOneMainRule : PageRuleBase
    {
        /// <summary>Creates the rule.</summary>
        internal LandmarkOneMainRule()
            : base(
                "landmark-one-main",
                new[] { "1.3.1" },
                A11yLevel.A,
                A11yImpact.Moderate,
                "Wrap the page content in one <main> element, and remove any other main landmark.",
                "https://www.w3.org/WAI/WCAG22/Understanding/info-and-relationships")
        {
        }

        /// <summary>Reports a page with no main landmark, and one finding per extra main landmark.</summary>
        /// <param name="document">The parsed page.</param>
        /// <param name="context">The page being audited.</param>
        /// <returns>One finding when the count is not one.</returns>
        public override IReadOnlyList<A11yFinding> Evaluate(HtmlDocument document, PageContext context)
        {
            List<A11yFinding> findings = new List<A11yFinding>();
            List<HtmlElement> mains = new List<HtmlElement>();
            for (int i = 0; i < document.AllElements.Count; i++)
            {
                HtmlElement element = document.AllElements[i];
                if (RuleSupport.IsHidden(element))
                {
                    continue;
                }

                if (string.Equals(RuleSupport.LandmarkRole(element), "main", StringComparison.Ordinal))
                {
                    mains.Add(element);
                }
            }

            if (mains.Count == 1)
            {
                return findings;
            }

            if (mains.Count == 0)
            {
                findings.Add(RuleSupport.Failed(
                    Rule,
                    document,
                    context,
                    RuleSupport.BodyOrRoot(document),
                    "This page has no main landmark. A screen reader user cannot jump past the menu to the content."));
                return findings;
            }

            for (int i = 0; i < mains.Count; i++)
            {
                findings.Add(RuleSupport.Failed(
                    Rule,
                    document,
                    context,
                    mains[i],
                    "This page has " + mains.Count
                    + " main landmarks. A screen reader user cannot tell which one holds the content. Keep one."));
            }

            return findings;
        }
    }
}
