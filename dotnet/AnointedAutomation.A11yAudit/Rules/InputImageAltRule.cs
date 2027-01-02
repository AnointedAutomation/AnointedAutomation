// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using AnointedAutomation.A11yAudit.Html;

namespace AnointedAutomation.A11yAudit.Rules
{

    /// <summary>WCAG 1.1.1: an image button must have alt text, because the alt is its label.</summary>
    internal sealed class InputImageAltRule : PageRuleBase
    {
        /// <summary>Creates the rule.</summary>
        internal InputImageAltRule()
            : base(
                "input-image-alt",
                new[] { "1.1.1" },
                A11yLevel.A,
                A11yImpact.Critical,
                "Give the image button an alt text that says what the button does.",
                "https://www.w3.org/WAI/WCAG22/Understanding/non-text-content")
        {
        }

        /// <summary>Reports every <c>&lt;input type="image"&gt;</c> without an alt attribute.</summary>
        /// <param name="document">The parsed page.</param>
        /// <param name="context">The page being audited.</param>
        /// <returns>One finding per image button.</returns>
        public override IReadOnlyList<A11yFinding> Evaluate(HtmlDocument document, PageContext context)
        {
            List<A11yFinding> findings = new List<A11yFinding>();
            foreach (HtmlElement input in Elements(document, "input"))
            {
                string? type = input.GetAttribute("type");
                if (type == null || !string.Equals(type.Trim(), "image", StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }
                if (input.HasAttribute("alt") || input.HasAttribute("aria-label") || input.HasAttribute("aria-labelledby"))
                {
                    continue;
                }

                findings.Add(RuleSupport.Failed(
                    Rule,
                    document,
                    context,
                    input,
                    "This image button has no alt text, so it has no name. Add alt text that says what the button does."));
            }

            return findings;
        }
    }
}
