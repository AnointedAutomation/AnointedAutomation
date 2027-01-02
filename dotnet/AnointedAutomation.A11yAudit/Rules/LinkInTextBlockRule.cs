// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Globalization;
using AnointedAutomation.A11yAudit.Html;

using static AnointedAutomation.A11yAudit.Rules.FormElements;

namespace AnointedAutomation.A11yAudit.Rules
{

    /// <summary>
    /// WCAG 1.4.1: a link inside a block of text must not rely on color alone. HTML cannot see the rendered contrast of
    /// the link, so the rule asks a person to look when the underline is missing.
    /// </summary>
    internal sealed class LinkInTextBlockRule : PageRuleBase
    {
        /// <summary>Creates the rule.</summary>
        internal LinkInTextBlockRule()
            : base(
                "link-in-text-block",
                new[] { "1.4.1" },
                A11yLevel.A,
                A11yImpact.Minor,
                "Underline the link inside body text, or give it another cue besides color.",
                "https://www.w3.org/WAI/WCAG22/Understanding/use-of-color")
        {
        }

        /// <summary>Reports the first inline underline-free link inside a paragraph of other text.</summary>
        /// <param name="document">The parsed page.</param>
        /// <param name="context">The page being audited.</param>
        /// <returns>One needs-review finding, or none when every link is underlined or alone in its paragraph.</returns>
        public override IReadOnlyList<A11yFinding> Evaluate(HtmlDocument document, PageContext context)
        {
            List<A11yFinding> findings = new List<A11yFinding>();
            foreach (HtmlElement link in Elements(document, "a"))
            {
                HtmlElement? parent = link.Parent;
                if (parent == null || !string.Equals(parent.TagName, "p", StringComparison.Ordinal))
                {
                    continue;
                }

                string paragraphText = parent.TextContent();
                string linkText = link.TextContent();
                if (paragraphText.Length <= linkText.Length)
                {
                    continue;
                }

                string? decoration = InlineStyle.Value(link.GetAttribute("style"), "text-decoration");
                if (decoration != null && decoration.ToLowerInvariant().Contains("underline", StringComparison.Ordinal))
                {
                    continue;
                }

                findings.Add(RuleSupport.Review(
                    Rule,
                    context,
                    link,
                    "This link sits in a block of text without an underline, so the only cue may be color. Check that the link is easy to tell apart."));
                return findings;
            }

            return findings;
        }
    }
}
