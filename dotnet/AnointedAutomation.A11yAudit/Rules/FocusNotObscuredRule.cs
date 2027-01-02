// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Globalization;
using AnointedAutomation.A11yAudit.Html;

using static AnointedAutomation.A11yAudit.Rules.FormElements;

namespace AnointedAutomation.A11yAudit.Rules
{

    /// <summary>
    /// WCAG 2.4.11: a focused element must not be hidden behind other content. A static audit sees only a fixed or
    /// sticky element, never whether it covers the focus, so it asks a person to look.
    /// </summary>
    internal sealed class FocusNotObscuredRule : PageRuleBase
    {
        /// <summary>Creates the rule.</summary>
        internal FocusNotObscuredRule()
            : base(
                "focus-not-obscured",
                new[] { "2.4.11" },
                A11yLevel.AA,
                A11yImpact.Moderate,
                "Make sure a bar that stays on screen does not hide the element with the keyboard focus.",
                "https://www.w3.org/WAI/WCAG22/Understanding/focus-not-obscured-minimum")
        {
        }

        /// <summary>Reports every element that the inline style keeps on screen.</summary>
        /// <param name="document">The parsed page.</param>
        /// <param name="context">The page being audited.</param>
        /// <returns>One needs-review finding per fixed or sticky element.</returns>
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

                string? position = InlineStyle.Value(element.GetAttribute("style"), "position");
                if (position == null)
                {
                    continue;
                }

                string value = position.Trim().ToLowerInvariant();
                if (!string.Equals(value, "fixed", StringComparison.Ordinal) && !string.Equals(value, "sticky", StringComparison.Ordinal))
                {
                    continue;
                }

                findings.Add(RuleSupport.Review(
                    Rule,
                    context,
                    element,
                    "This element stays on screen while the page scrolls. Check that it does not cover the element with the keyboard focus."));
            }

            return findings;
        }
    }
}
