// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Globalization;
using AnointedAutomation.A11yAudit.Html;

using static AnointedAutomation.A11yAudit.Rules.FormElements;

namespace AnointedAutomation.A11yAudit.Rules
{

    /// <summary>
    /// WCAG 2.5.7: a drag action needs a single-pointer alternative. A static audit sees the draggable element, never
    /// the alternative, so it asks a person to look.
    /// </summary>
    internal sealed class DraggingMovementsRule : PageRuleBase
    {
        /// <summary>Creates the rule.</summary>
        internal DraggingMovementsRule()
            : base(
                "dragging-movements",
                new[] { "2.5.7" },
                A11yLevel.AA,
                A11yImpact.Moderate,
                "Offer a button or a menu beside a drag action, so a person can move the item without dragging.",
                "https://www.w3.org/WAI/WCAG22/Understanding/dragging-movements")
        {
        }

        /// <summary>Reports every element that a person drags.</summary>
        /// <param name="document">The parsed page.</param>
        /// <param name="context">The page being audited.</param>
        /// <returns>One needs-review finding per draggable element.</returns>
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

                string? draggable = element.GetAttribute("draggable");
                bool dragged = draggable != null && string.Equals(draggable.Trim(), "true", StringComparison.OrdinalIgnoreCase);
                if (!dragged && !element.HasAttribute("ondragstart"))
                {
                    continue;
                }

                findings.Add(RuleSupport.Review(
                    Rule,
                    context,
                    element,
                    "This element can be dragged. Check that a person who cannot drag can move it another way, such as a button or a menu."));
            }

            return findings;
        }
    }
}
