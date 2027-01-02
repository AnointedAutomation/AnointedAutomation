// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Globalization;
using AnointedAutomation.A11yAudit.Html;

using static AnointedAutomation.A11yAudit.Rules.FormElements;

namespace AnointedAutomation.A11yAudit.Rules
{

    /// <summary>WCAG 2.4.3: a positive tabindex breaks the order of the keyboard, so a person loses their place.</summary>
    internal sealed class TabindexRule : PageRuleBase
    {
        /// <summary>Creates the rule.</summary>
        internal TabindexRule()
            : base(
                "tabindex",
                new[] { "2.4.3" },
                A11yLevel.A,
                A11yImpact.Serious,
                "Remove tabindex values above zero; use the natural order of the page, and tabindex=\"0\" or \"-1\" when you must.",
                "https://www.w3.org/WAI/WCAG22/Understanding/focus-order")
        {
        }

        /// <summary>Reports every element whose tabindex is a positive number.</summary>
        /// <param name="document">The parsed page.</param>
        /// <param name="context">The page being audited.</param>
        /// <returns>One finding per element with a positive tabindex.</returns>
        public override IReadOnlyList<A11yFinding> Evaluate(HtmlDocument document, PageContext context)
        {
            List<A11yFinding> findings = new List<A11yFinding>();
            for (int i = 0; i < document.AllElements.Count; i++)
            {
                HtmlElement element = document.AllElements[i];
                string? tabindex = element.GetAttribute("tabindex");
                if (tabindex == null || RuleSupport.IsHidden(element))
                {
                    continue;
                }

                int value;
                if (!int.TryParse(tabindex.Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out value) || value <= 0)
                {
                    continue;
                }

                findings.Add(RuleSupport.Failed(
                    Rule,
                    document,
                    context,
                    element,
                    "This element has tabindex=\"" + value
                    + "\", so it jumps ahead of the other content in the keyboard order. Remove the positive value."));
            }

            return findings;
        }
    }
}
