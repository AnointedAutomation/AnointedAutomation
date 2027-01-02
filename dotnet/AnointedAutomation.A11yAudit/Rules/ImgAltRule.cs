// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using AnointedAutomation.A11yAudit.Html;

namespace AnointedAutomation.A11yAudit.Rules
{

    /// <summary>WCAG 1.1.1: an image must say what it shows, or say that it is decoration.</summary>
    internal sealed class ImgAltRule : PageRuleBase
    {
        /// <summary>Creates the rule.</summary>
        internal ImgAltRule()
            : base(
                "img-alt",
                new[] { "1.1.1" },
                A11yLevel.A,
                A11yImpact.Critical,
                "Describe the image in its alt text, or use alt=\"\" when it is decoration.",
                "https://www.w3.org/WAI/WCAG22/Understanding/non-text-content")
        {
        }

        /// <summary>
        /// Reports every image with no alt text, a whitespace-only alt or no name, and passes an image that carries an
        /// empty alt (decoration) or a presentation role.
        /// </summary>
        /// <param name="document">The parsed page.</param>
        /// <param name="context">The page being audited.</param>
        /// <returns>One finding per image.</returns>
        public override IReadOnlyList<A11yFinding> Evaluate(HtmlDocument document, PageContext context)
        {
            List<A11yFinding> findings = new List<A11yFinding>();
            foreach (HtmlElement image in Elements(document, "img"))
            {
                string? role = image.GetAttribute("role");
                if (role != null)
                {
                    string trimmedRole = role.Trim();
                    if (string.Equals(trimmedRole, "presentation", StringComparison.OrdinalIgnoreCase)
                        || string.Equals(trimmedRole, "none", StringComparison.OrdinalIgnoreCase))
                    {
                        continue;
                    }
                }

                string? alt = image.GetAttribute("alt");
                if (alt != null && (alt.Length == 0 || alt.Trim().Length > 0))
                {
                    continue;
                }

                string? src = image.GetAttribute("src");
                string message = "This image has no alt text"
                    + (string.IsNullOrWhiteSpace(src) ? string.Empty : " (" + Shorten(src) + ")")
                    + ". Screen readers announce the file name or nothing at all.";
                findings.Add(RuleSupport.Failed(Rule, document, context, image, message));
            }

            return findings;
        }

        /// <summary>Cuts a URL to a readable length for a message.</summary>
        /// <param name="value">The URL.</param>
        /// <returns>The URL, cut to 80 characters.</returns>
        private static string Shorten(string value)
        {
            string trimmed = value.Trim();
            return trimmed.Length <= 80 ? trimmed : trimmed.Substring(0, 80);
        }
    }
}
