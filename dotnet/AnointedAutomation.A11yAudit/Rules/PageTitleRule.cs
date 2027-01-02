// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using AnointedAutomation.A11yAudit.Html;

namespace AnointedAutomation.A11yAudit.Rules
{

    /// <summary>WCAG 2.4.2: the page must have a title that says what it is.</summary>
    internal sealed class PageTitleRule : PageRuleBase
    {
        /// <summary>Creates the rule.</summary>
        internal PageTitleRule()
            : base(
                "page-title",
                new[] { "2.4.2" },
                A11yLevel.A,
                A11yImpact.Serious,
                "Give the page a <title> that names it, for example <title>Contact us</title>.",
                "https://www.w3.org/WAI/WCAG22/Understanding/page-titled")
        {
        }

        /// <summary>Reports a missing or blank <c>title</c>.</summary>
        /// <param name="document">The parsed page.</param>
        /// <param name="context">The page being audited.</param>
        /// <returns>One finding when the page has no usable title.</returns>
        public override IReadOnlyList<A11yFinding> Evaluate(HtmlDocument document, PageContext context)
        {
            List<A11yFinding> findings = new List<A11yFinding>();
            HtmlElement? title = null;
            for (int i = 0; i < document.AllElements.Count; i++)
            {
                if (string.Equals(document.AllElements[i].TagName, "title", StringComparison.Ordinal))
                {
                    title = document.AllElements[i];
                    break;
                }
            }

            if (title != null && title.TextContent().Length > 0)
            {
                return findings;
            }

            HtmlElement target = title == null ? document.Root : title;
            string message = title == null
                ? "The page has no <title>. Screen readers and browser tabs show nothing for it."
                : "The page has an empty <title>. Screen readers and browser tabs show nothing for it.";
            findings.Add(RuleSupport.Failed(Rule, document, context, target, message));
            return findings;
        }
    }
}
