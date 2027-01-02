// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using AnointedAutomation.A11yAudit.Html;

namespace AnointedAutomation.A11yAudit.Rules
{

    /// <summary>WCAG 1.3.1, 3.3.2 and 4.1.2: a form control must have a label that says what to enter.</summary>
    internal sealed class FormControlLabelRule : PageRuleBase
    {
        /// <summary>Creates the rule.</summary>
        internal FormControlLabelRule()
            : base(
                "form-control-label",
                new[] { "1.3.1", "3.3.2", "4.1.2" },
                A11yLevel.A,
                A11yImpact.Critical,
                "Give the field a <label for> that names it, or an aria-label.",
                "https://www.w3.org/WAI/WCAG22/Understanding/labels-or-instructions")
        {
        }

        /// <summary>Reports every input, select and textarea that needs a label and has none.</summary>
        /// <param name="document">The parsed page.</param>
        /// <param name="context">The page being audited.</param>
        /// <returns>One finding per unlabelled control.</returns>
        public override IReadOnlyList<A11yFinding> Evaluate(HtmlDocument document, PageContext context)
        {
            List<A11yFinding> findings = new List<A11yFinding>();
            for (int i = 0; i < document.AllElements.Count; i++)
            {
                HtmlElement element = document.AllElements[i];
                if (!RuleSupport.NeedsLabel(element) || RuleSupport.IsHidden(element)
                    || AccessibleName.Compute(document, element).Name.Length > 0)
                {
                    continue;
                }

                findings.Add(RuleSupport.Failed(
                    Rule,
                    document,
                    context,
                    element,
                    "This form field has no label, so a screen reader does not say what to type. Add a <label for> or an aria-label."));
            }

            return findings;
        }
    }
}
