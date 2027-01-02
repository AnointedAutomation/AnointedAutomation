// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Globalization;
using AnointedAutomation.A11yAudit.Html;

using static AnointedAutomation.A11yAudit.Rules.FormElements;

namespace AnointedAutomation.A11yAudit.Rules
{

    /// <summary>WCAG 2.2.2: content must not scroll by itself without a way to stop it.</summary>
    internal sealed class MarqueeRule : PageRuleBase
    {
        /// <summary>Creates the rule.</summary>
        internal MarqueeRule()
            : base(
                "marquee",
                new[] { "2.2.2" },
                A11yLevel.A,
                A11yImpact.Serious,
                "Remove the marquee element; moving text cannot be paused and is hard to read.",
                "https://www.w3.org/WAI/WCAG22/Understanding/pause-stop-hide")
        {
        }

        /// <summary>Reports every marquee element.</summary>
        /// <param name="document">The parsed page.</param>
        /// <param name="context">The page being audited.</param>
        /// <returns>One finding per marquee element.</returns>
        public override IReadOnlyList<A11yFinding> Evaluate(HtmlDocument document, PageContext context)
        {
            List<A11yFinding> findings = new List<A11yFinding>();
            foreach (HtmlElement element in Elements(document, "marquee"))
            {
                findings.Add(RuleSupport.Failed(
                    Rule,
                    document,
                    context,
                    element,
                    "This marquee element moves text on its own and offers no way to stop it. Remove the element."));
            }

            return findings;
        }
    }
}
