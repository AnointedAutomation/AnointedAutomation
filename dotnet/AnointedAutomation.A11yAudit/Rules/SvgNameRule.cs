// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using AnointedAutomation.A11yAudit.Html;

namespace AnointedAutomation.A11yAudit.Rules
{

    /// <summary>WCAG 1.1.1: an SVG that carries a role of img must have a name.</summary>
    internal sealed class SvgNameRule : PageRuleBase
    {
        /// <summary>Creates the rule.</summary>
        internal SvgNameRule()
            : base(
                "svg-name",
                new[] { "1.1.1" },
                A11yLevel.A,
                A11yImpact.Serious,
                "Give the image a <title> element or an aria-label, so a screen reader can read it.",
                "https://www.w3.org/WAI/WCAG22/Understanding/non-text-content")
        {
        }

        /// <summary>Reports every <c>svg</c> with an image role and no title, aria-label or aria-labelledby.</summary>
        /// <param name="document">The parsed page.</param>
        /// <param name="context">The page being audited.</param>
        /// <returns>One finding per unnamed image SVG.</returns>
        public override IReadOnlyList<A11yFinding> Evaluate(HtmlDocument document, PageContext context)
        {
            List<A11yFinding> findings = new List<A11yFinding>();
            foreach (HtmlElement svg in Elements(document, "svg"))
            {
                string? role = svg.GetAttribute("role");
                if (role == null || !string.Equals(role.Trim(), "img", StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }
                if (svg.HasAttribute("aria-label") || svg.HasAttribute("aria-labelledby"))
                {
                    continue;
                }

                bool hasTitle = false;
                for (int i = 0; i < svg.Children.Count; i++)
                {
                    if (string.Equals(svg.Children[i].TagName, "title", StringComparison.Ordinal))
                    {
                        hasTitle = true;
                        break;
                    }
                }
                if (hasTitle)
                {
                    continue;
                }

                findings.Add(RuleSupport.Failed(
                    Rule,
                    document,
                    context,
                    svg,
                    "This image SVG has no name. Add a <title> element or an aria-label that says what it shows."));
            }

            return findings;
        }
    }
}
