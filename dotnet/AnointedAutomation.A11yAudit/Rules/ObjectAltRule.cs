// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using AnointedAutomation.A11yAudit.Html;

namespace AnointedAutomation.A11yAudit.Rules
{

    /// <summary>WCAG 1.1.1: a file or moving picture embedded with <c>object</c> must say what it holds.</summary>
    internal sealed class ObjectAltRule : PageRuleBase
    {
        /// <summary>Creates the rule.</summary>
        internal ObjectAltRule()
            : base(
                "object-alt",
                new[] { "1.1.1" },
                A11yLevel.A,
                A11yImpact.Serious,
                "Give the embedded file a title, an aria-label or a short text description inside it.",
                "https://www.w3.org/WAI/WCAG22/Understanding/non-text-content")
        {
        }

        /// <summary>Reports every object with no name and no text, and asks for a review when a template may supply one.</summary>
        /// <param name="document">The parsed page.</param>
        /// <param name="context">The page being audited.</param>
        /// <returns>One finding per unnamed object.</returns>
        public override IReadOnlyList<A11yFinding> Evaluate(HtmlDocument document, PageContext context)
        {
            List<A11yFinding> findings = new List<A11yFinding>();
            foreach (HtmlElement element in Elements(document, "object"))
            {
                AccessibleNameResult name = AccessibleName.Compute(document, element);
                if (name.Name.Length > 0 || element.TextContent().Length > 0)
                {
                    continue;
                }

                string message = "This embedded file has no name and no text, so a screen reader gives no idea what it holds. Add a title, an aria-label or a short text description.";
                findings.Add(name.dynamic
                    ? RuleSupport.Review(Rule, context, element, message + " The page may fill the name in at run time, so check it in a browser.")
                    : RuleSupport.Failed(Rule, document, context, element, message));
            }

            return findings;
        }
    }
}
