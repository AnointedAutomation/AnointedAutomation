// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using AnointedAutomation.A11yAudit.Html;

namespace AnointedAutomation.A11yAudit.Rules
{

    /// <summary>WCAG 2.4.1: a link that points inside the page must reach an element that exists.</summary>
    internal sealed class SkipLinkTargetRule : PageRuleBase
    {
        /// <summary>Creates the rule.</summary>
        internal SkipLinkTargetRule()
            : base(
                "skip-link-target",
                new[] { "2.4.1" },
                A11yLevel.A,
                A11yImpact.Moderate,
                "Point the in-page link at an id that exists, for example href=\"#main\" on an element with id=\"main\".",
                "https://www.w3.org/WAI/WCAG22/Understanding/bypass-blocks")
        {
        }

        /// <summary>Reports every in-page link whose target id no element carries.</summary>
        /// <param name="document">The parsed page.</param>
        /// <param name="context">The page being audited.</param>
        /// <returns>One finding per broken in-page link.</returns>
        public override IReadOnlyList<A11yFinding> Evaluate(HtmlDocument document, PageContext context)
        {
            List<A11yFinding> findings = new List<A11yFinding>();
            foreach (HtmlElement link in Elements(document, "a"))
            {
                string? href = link.GetAttribute("href");
                if (href == null)
                {
                    continue;
                }

                string target = href.Trim();
                if (target.Length < 2 || target[0] != '#')
                {
                    continue;
                }

                string id = target.Substring(1);
                if (RuleSupport.HasIdOrName(document, id))
                {
                    continue;
                }

                findings.Add(RuleSupport.Failed(
                    Rule,
                    document,
                    context,
                    link,
                    "This link points at \"" + target + "\", but no element on the page has that id, so the link does nothing."));
            }

            return findings;
        }
    }
}
