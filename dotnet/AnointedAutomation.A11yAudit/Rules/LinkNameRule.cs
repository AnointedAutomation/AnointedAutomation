// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using AnointedAutomation.A11yAudit.Html;

namespace AnointedAutomation.A11yAudit.Rules
{

    /// <summary>WCAG 2.4.4: a link must say where it goes, also when it is only an image.</summary>
    internal sealed class LinkNameRule : PageRuleBase
    {
        /// <summary>Creates the rule.</summary>
        internal LinkNameRule()
            : base(
                "link-name",
                new[] { "2.4.4", "4.1.2" },
                A11yLevel.A,
                A11yImpact.Serious,
                "Put text inside the link, or give it an aria-label, and give an image link alt text.",
                "https://www.w3.org/WAI/WCAG22/Understanding/link-purpose-in-context")
        {
        }

        /// <summary>Reports every link with an href and no name.</summary>
        /// <param name="document">The parsed page.</param>
        /// <param name="context">The page being audited.</param>
        /// <returns>One finding per unnamed link.</returns>
        public override IReadOnlyList<A11yFinding> Evaluate(HtmlDocument document, PageContext context)
        {
            List<A11yFinding> findings = new List<A11yFinding>();
            foreach (HtmlElement link in Elements(document, "a"))
            {
                if (!link.HasAttribute("href"))
                {
                    continue;
                }
                if (AccessibleName.Compute(document, link).Name.Length > 0)
                {
                    continue;
                }

                findings.Add(RuleSupport.Failed(
                    Rule,
                    document,
                    context,
                    link,
                    "This link has no name, so a screen reader cannot say where it goes. Add link text or an aria-label."));
            }

            return findings;
        }
    }
}
