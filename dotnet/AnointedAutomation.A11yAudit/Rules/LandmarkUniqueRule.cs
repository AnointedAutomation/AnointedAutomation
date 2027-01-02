// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using AnointedAutomation.A11yAudit.Html;

namespace AnointedAutomation.A11yAudit.Rules
{

    /// <summary>WCAG 1.3.1: two landmarks of one kind need different names, so a screen reader can tell them apart.</summary>
    internal sealed class LandmarkUniqueRule : PageRuleBase
    {
        /// <summary>Creates the rule.</summary>
        internal LandmarkUniqueRule()
            : base(
                "landmark-unique",
                new[] { "1.3.1" },
                A11yLevel.A,
                A11yImpact.Moderate,
                "Give each landmark of the same kind its own name, for example aria-label=\"Main menu\" and \"Footer menu\".",
                "https://www.w3.org/WAI/WCAG22/Understanding/info-and-relationships")
        {
        }

        /// <summary>Reports each landmark whose kind and name pair was already used by an earlier landmark.</summary>
        /// <param name="document">The parsed page.</param>
        /// <param name="context">The page being audited.</param>
        /// <returns>One finding per landmark that repeats a kind and name pair.</returns>
        public override IReadOnlyList<A11yFinding> Evaluate(HtmlDocument document, PageContext context)
        {
            List<A11yFinding> findings = new List<A11yFinding>();
            HashSet<string> seen = new HashSet<string>(StringComparer.Ordinal);
            for (int i = 0; i < document.AllElements.Count; i++)
            {
                HtmlElement element = document.AllElements[i];
                string role = RuleSupport.LandmarkRole(element);
                if (role.Length == 0 || RuleSupport.IsHidden(element))
                {
                    continue;
                }

                string key = role + "|" + AccessibleName.Compute(document, element).Name.ToLowerInvariant();
                if (seen.Add(key))
                {
                    continue;
                }

                findings.Add(RuleSupport.Failed(
                    Rule,
                    document,
                    context,
                    element,
                    "This page has two " + role
                    + " landmarks with the same name, so a screen reader cannot tell them apart. Give each one its own name."));
            }

            return findings;
        }
    }
}
