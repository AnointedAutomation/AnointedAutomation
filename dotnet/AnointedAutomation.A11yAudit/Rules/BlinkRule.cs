// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Globalization;
using AnointedAutomation.A11yAudit.Html;

using static AnointedAutomation.A11yAudit.Rules.FormElements;

namespace AnointedAutomation.A11yAudit.Rules
{

    /// <summary>WCAG 2.2.2: content must not blink, because a person can control a blink no more than a camera can.</summary>
    internal sealed class BlinkRule : PageRuleBase
    {
        /// <summary>Creates the rule.</summary>
        internal BlinkRule()
            : base(
                "blink",
                new[] { "2.2.2" },
                A11yLevel.A,
                A11yImpact.Serious,
                "Remove the blink element; blink text cannot be paused or read.",
                "https://www.w3.org/WAI/WCAG22/Understanding/pause-stop-hide")
        {
        }

        /// <summary>Reports every blink element.</summary>
        /// <param name="document">The parsed page.</param>
        /// <param name="context">The page being audited.</param>
        /// <returns>One finding per blink element.</returns>
        public override IReadOnlyList<A11yFinding> Evaluate(HtmlDocument document, PageContext context)
        {
            List<A11yFinding> findings = new List<A11yFinding>();
            foreach (HtmlElement element in Elements(document, "blink"))
            {
                findings.Add(RuleSupport.Failed(
                    Rule,
                    document,
                    context,
                    element,
                    "This blink element flashes text, and a person cannot pause it. Remove the element."));
            }

            return findings;
        }
    }
}
