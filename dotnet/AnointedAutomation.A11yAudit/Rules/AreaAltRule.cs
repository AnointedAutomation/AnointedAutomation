// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using AnointedAutomation.A11yAudit.Html;

namespace AnointedAutomation.A11yAudit.Rules
{
    /// <summary>WCAG 1.1.1, 2.4.4 and 4.1.2: a clickable area of an image map must say where it goes.</summary>
    internal sealed class AreaAltRule : PageRuleBase
    {
        /// <summary>Creates the rule.</summary>
        internal AreaAltRule()
            : base(
                "area-alt",
                new[] { "1.1.1", "2.4.4", "4.1.2" },
                A11yLevel.A,
                A11yImpact.Critical,
                "Give every area in the image map alt text that says where it goes.",
                "https://www.w3.org/WAI/WCAG22/Understanding/non-text-content")
        {
        }

        /// <summary>Reports every clickable area with no name, and asks for a review when a template may supply one.</summary>
        /// <param name="document">The parsed page.</param>
        /// <param name="context">The page being audited.</param>
        /// <returns>One finding per unnamed area.</returns>
        public override IReadOnlyList<A11yFinding> Evaluate(HtmlDocument document, PageContext context)
        {
            List<A11yFinding> findings = new List<A11yFinding>();
            foreach (HtmlElement area in Elements(document, "area"))
            {
                if (!area.HasAttribute("href"))
                {
                    continue;
                }

                AccessibleNameResult name = AccessibleName.Compute(document, area);
                if (name.Name.Length > 0)
                {
                    continue;
                }

                string message = "This area of the image map has no name, so a screen reader cannot say where it goes. Add alt text or an aria-label.";
                findings.Add(name.dynamic
                    ? RuleSupport.Review(Rule, context, area, message + " The page may fill the name in at run time, so check it in a browser.")
                    : RuleSupport.Failed(Rule, document, context, area, message));
            }

            return findings;
        }
    }
}
