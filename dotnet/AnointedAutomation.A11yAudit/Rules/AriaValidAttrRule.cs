// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Globalization;
using AnointedAutomation.A11yAudit.Html;

namespace AnointedAutomation.A11yAudit.Rules
{
    /// <summary>WCAG 4.1.2: every <c>aria-*</c> attribute must be a real WAI-ARIA 1.2 state or property.</summary>
    internal sealed class AriaValidAttrRule : PageRuleBase
    {
        /// <summary>Creates the rule.</summary>
        internal AriaValidAttrRule()
            : base(
                "aria-valid-attr",
                new[] { "4.1.2" },
                A11yLevel.A,
                A11yImpact.Critical,
                "Remove the invented aria- attribute, or use the real WAI-ARIA name.",
                "https://www.w3.org/WAI/WCAG22/Understanding/name-role-value")
        {
        }

        /// <summary>Reports every attribute that starts with <c>aria-</c> and is not in WAI-ARIA 1.2.</summary>
        /// <param name="document">The parsed page.</param>
        /// <param name="context">The page being audited.</param>
        /// <returns>One finding per unknown attribute.</returns>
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

                IReadOnlyList<KeyValuePair<string, string>> attributes = element.Attributes;
                for (int a = 0; a < attributes.Count; a++)
                {
                    string name = attributes[a].Key.ToLowerInvariant();
                    if (!name.StartsWith("aria-", StringComparison.Ordinal) || AriaTables.IsKnownAttribute(name))
                    {
                        continue;
                    }

                    findings.Add(RuleSupport.Failed(
                        Rule,
                        document,
                        context,
                        element,
                        "The attribute \"" + name + "\" is not a WAI-ARIA 1.2 attribute, so a screen reader ignores it. Remove it or use the real name."));
                }
            }

            return findings;
        }
    }
}
