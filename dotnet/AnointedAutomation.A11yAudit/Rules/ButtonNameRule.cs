// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using AnointedAutomation.A11yAudit.Html;

namespace AnointedAutomation.A11yAudit.Rules
{

    /// <summary>WCAG 4.1.2: a button must have a name a screen reader can read.</summary>
    internal sealed class ButtonNameRule : PageRuleBase
    {
        /// <summary>Creates the rule.</summary>
        internal ButtonNameRule()
            : base(
                "button-name",
                new[] { "4.1.2" },
                A11yLevel.A,
                A11yImpact.Critical,
                "Put text inside the button, or give it an aria-label.",
                "https://www.w3.org/WAI/WCAG22/Understanding/name-role-value")
        {
        }

        /// <summary>Reports every button with no text, aria-label, labelled-by, title or named image inside.</summary>
        /// <param name="document">The parsed page.</param>
        /// <param name="context">The page being audited.</param>
        /// <returns>One finding per unnamed button.</returns>
        public override IReadOnlyList<A11yFinding> Evaluate(HtmlDocument document, PageContext context)
        {
            List<A11yFinding> findings = new List<A11yFinding>();
            foreach (HtmlElement button in Elements(document, "button"))
            {
                if (AccessibleName.Compute(document, button).Name.Length > 0)
                {
                    continue;
                }

                findings.Add(RuleSupport.Failed(
                    Rule,
                    document,
                    context,
                    button,
                    "This button has no name, so a screen reader reads \"button\" and nothing else. Add text or an aria-label."));
            }

            return findings;
        }
    }
}
