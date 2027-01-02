// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using AnointedAutomation.A11yAudit.Html;

namespace AnointedAutomation.A11yAudit.Rules
{

    /// <summary>WCAG 1.3.1 and 2.4.6: a page needs a top-level heading that says what the page is.</summary>
    internal sealed class PageHasHeadingOneRule : PageRuleBase
    {
        /// <summary>Creates the rule.</summary>
        internal PageHasHeadingOneRule()
            : base(
                "page-has-heading-one",
                new[] { "1.3.1", "2.4.6" },
                A11yLevel.AA,
                A11yImpact.Moderate,
                "Give the page one visible h1 that names it, and use the other heading levels below it.",
                "https://www.w3.org/WAI/WCAG22/Understanding/headings-and-labels")
        {
        }

        /// <summary>Reports a page with no visible <c>h1</c> and no element that carries a level-1 heading role.</summary>
        /// <param name="document">The parsed page.</param>
        /// <param name="context">The page being audited.</param>
        /// <returns>One finding on the page when the first-level heading is missing.</returns>
        public override IReadOnlyList<A11yFinding> Evaluate(HtmlDocument document, PageContext context)
        {
            List<A11yFinding> findings = new List<A11yFinding>();
            for (int i = 0; i < document.AllElements.Count; i++)
            {
                HtmlElement element = document.AllElements[i];
                if (RuleSupport.IsHidden(element))
                {
                    continue;
                }

                if (RuleSupport.HeadingLevel(element) == 1)
                {
                    return findings;
                }

                string? role = element.GetAttribute("role");
                if (role == null || !string.Equals(role.Trim(), "heading", StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                string? ariaLevel = element.GetAttribute("aria-level");
                if (ariaLevel != null && string.Equals(ariaLevel.Trim(), "1", StringComparison.Ordinal))
                {
                    return findings;
                }
            }

            findings.Add(RuleSupport.Failed(
                Rule,
                document,
                context,
                RuleSupport.BodyOrRoot(document),
                "This page has no visible h1, so a screen reader user does not hear what the page is about first. Add one h1 that names the page."));
            return findings;
        }
    }
}
