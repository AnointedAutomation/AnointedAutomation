// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using AnointedAutomation.A11yAudit.Html;

namespace AnointedAutomation.A11yAudit.Rules
{

    /// <summary>WCAG 1.3.1: a list item must sit inside a list, or a screen reader does not announce it as one.</summary>
    internal sealed class ListItemRule : PageRuleBase
    {
        /// <summary>Creates the rule.</summary>
        internal ListItemRule()
            : base(
                "listitem",
                new[] { "1.3.1" },
                A11yLevel.A,
                A11yImpact.Serious,
                "Put every li element inside a ul, ol or menu element.",
                "https://www.w3.org/WAI/WCAG22/Understanding/info-and-relationships")
        {
        }

        /// <summary>Reports every list item whose parent is not a list.</summary>
        /// <param name="document">The parsed page.</param>
        /// <param name="context">The page being audited.</param>
        /// <returns>One finding per list item outside a list.</returns>
        public override IReadOnlyList<A11yFinding> Evaluate(HtmlDocument document, PageContext context)
        {
            List<A11yFinding> findings = new List<A11yFinding>();
            foreach (HtmlElement item in Elements(document, "li"))
            {
                HtmlElement? parent = item.Parent;
                if (parent == null)
                {
                    continue;
                }

                string tag = parent.TagName;
                if (string.Equals(tag, "ul", StringComparison.Ordinal)
                    || string.Equals(tag, "ol", StringComparison.Ordinal)
                    || string.Equals(tag, "menu", StringComparison.Ordinal))
                {
                    continue;
                }

                string? role = parent.GetAttribute("role");
                if (role != null && string.Equals(role.Trim(), "list", StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                findings.Add(RuleSupport.Failed(
                    Rule,
                    document,
                    context,
                    item,
                    "This list item sits inside a <" + tag
                    + ">, not a list, so a screen reader does not read it as an item. Move it into a ul, ol or menu."));
            }

            return findings;
        }
    }
}
