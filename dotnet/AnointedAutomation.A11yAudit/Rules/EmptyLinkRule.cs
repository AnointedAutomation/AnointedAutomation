// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using AnointedAutomation.A11yAudit.Html;

namespace AnointedAutomation.A11yAudit.Rules
{

    /// <summary>WCAG 2.4.4: an empty anchor that goes nowhere only confuses the keyboard.</summary>
    internal sealed class EmptyLinkRule : PageRuleBase
    {
        /// <summary>Creates the rule.</summary>
        internal EmptyLinkRule()
            : base(
                "empty-link",
                new[] { "2.4.4" },
                A11yLevel.A,
                A11yImpact.Minor,
                "Delete the empty link, or give it text that says where it goes.",
                "https://www.w3.org/WAI/WCAG22/Understanding/link-purpose-in-context")
        {
        }

        /// <summary>Reports every <c>a</c> with no href, no role, no name or id and no text.</summary>
        /// <param name="document">The parsed page.</param>
        /// <param name="context">The page being audited.</param>
        /// <returns>One finding per dead anchor.</returns>
        public override IReadOnlyList<A11yFinding> Evaluate(HtmlDocument document, PageContext context)
        {
            List<A11yFinding> findings = new List<A11yFinding>();
            foreach (HtmlElement link in Elements(document, "a"))
            {
                if (link.HasAttribute("href") || link.HasAttribute("role") || link.HasAttribute("name")
                    || link.HasAttribute("id"))
                {
                    continue;
                }
                if (link.TextContent().Length > 0)
                {
                    continue;
                }

                findings.Add(RuleSupport.Failed(
                    Rule,
                    document,
                    context,
                    link,
                    "This anchor has no link text and no address, so a keyboard user can land on nothing. Delete it or give it a destination and text."));
            }

            return findings;
        }
    }
}
