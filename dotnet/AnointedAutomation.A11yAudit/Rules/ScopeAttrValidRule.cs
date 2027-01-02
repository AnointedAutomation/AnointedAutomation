// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using AnointedAutomation.A11yAudit.Html;

namespace AnointedAutomation.A11yAudit.Rules
{

    /// <summary>WCAG 1.3.1: a scope attribute is valid on a header cell only, and only with the four values HTML defines.</summary>
    internal sealed class ScopeAttrValidRule : PageRuleBase
    {
        /// <summary>The values a scope attribute may carry.</summary>
        private static readonly HashSet<string> Values = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "row", "col", "rowgroup", "colgroup"
        };

        /// <summary>Creates the rule.</summary>
        internal ScopeAttrValidRule()
            : base(
                "scope-attr-valid",
                new[] { "1.3.1" },
                A11yLevel.A,
                A11yImpact.Moderate,
                "Put scope on a th element only, with the value row, col, rowgroup or colgroup.",
                "https://www.w3.org/WAI/WCAG22/Understanding/info-and-relationships")
        {
        }

        /// <summary>Reports every scope on a non-header cell and every header cell with an unknown scope value.</summary>
        /// <param name="document">The parsed page.</param>
        /// <param name="context">The page being audited.</param>
        /// <returns>One finding per invalid scope attribute.</returns>
        public override IReadOnlyList<A11yFinding> Evaluate(HtmlDocument document, PageContext context)
        {
            List<A11yFinding> findings = new List<A11yFinding>();
            for (int i = 0; i < document.AllElements.Count; i++)
            {
                HtmlElement element = document.AllElements[i];
                string? scope = element.GetAttribute("scope");
                if (scope == null || RuleSupport.IsHidden(element))
                {
                    continue;
                }

                if (!string.Equals(element.TagName, "th", StringComparison.Ordinal))
                {
                    findings.Add(RuleSupport.Failed(
                        Rule,
                        document,
                        context,
                        element,
                        "This <" + element.TagName
                        + "> carries a scope attribute, which HTML allows on a th element only. Move the scope to the header cell or remove it."));
                    continue;
                }

                if (Values.Contains(scope.Trim()))
                {
                    continue;
                }

                findings.Add(RuleSupport.Failed(
                    Rule,
                    document,
                    context,
                    element,
                    "The scope value \"" + scope.Trim()
                    + "\" is not row, col, rowgroup or colgroup, so a screen reader ignores it."));
            }

            return findings;
        }
    }
}
