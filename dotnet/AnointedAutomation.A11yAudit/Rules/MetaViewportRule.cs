// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Globalization;
using AnointedAutomation.A11yAudit.Html;

using static AnointedAutomation.A11yAudit.Rules.FormElements;

namespace AnointedAutomation.A11yAudit.Rules
{

    /// <summary>WCAG 1.4.4: the viewport must let a person zoom the text.</summary>
    internal sealed class MetaViewportRule : PageRuleBase
    {
        /// <summary>The smallest maximum-scale WCAG accepts.</summary>
        private const double SmallestMaximumScale = 2;

        /// <summary>Creates the rule.</summary>
        internal MetaViewportRule()
            : base(
                "meta-viewport",
                new[] { "1.4.4" },
                A11yLevel.AA,
                A11yImpact.Critical,
                "Remove user-scalable=no and maximum-scale from the viewport tag, so a person can zoom the text.",
                "https://www.w3.org/WAI/WCAG22/Understanding/resize-text")
        {
        }

        /// <summary>Reports a viewport that blocks zoom or caps the scale below 2.</summary>
        /// <param name="document">The parsed page.</param>
        /// <param name="context">The page being audited.</param>
        /// <returns>One finding per blocking viewport tag.</returns>
        public override IReadOnlyList<A11yFinding> Evaluate(HtmlDocument document, PageContext context)
        {
            List<A11yFinding> findings = new List<A11yFinding>();
            foreach (HtmlElement meta in Elements(document, "meta"))
            {
                string? name = meta.GetAttribute("name");
                if (name == null || !string.Equals(name.Trim(), "viewport", StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                string? content = meta.GetAttribute("content");
                if (content == null)
                {
                    continue;
                }

                string[] parts = content.Split(',');
                for (int i = 0; i < parts.Length; i++)
                {
                    CheckSetting(parts[i], document, context, meta, findings);
                }
            }

            return findings;
        }

        private void CheckSetting(string setting, HtmlDocument document, PageContext context, HtmlElement meta, List<A11yFinding> findings)
        {
            string[] pair = setting.Split('=');
            if (pair.Length < 2)
            {
                return;
            }

            string key = pair[0].Trim().ToLowerInvariant();
            string value = pair[1].Trim();
            if (string.Equals(key, "user-scalable", StringComparison.Ordinal))
            {
                if (string.Equals(value, "no", StringComparison.OrdinalIgnoreCase)
                    || string.Equals(value, "0", StringComparison.Ordinal))
                {
                    findings.Add(RuleSupport.Failed(
                        Rule,
                        document,
                        context,
                        meta,
                        "The viewport tag blocks zoom with user-scalable=" + value
                        + ", so a person who needs larger text cannot enlarge it. Remove user-scalable."));
                }
                return;
            }

            if (!string.Equals(key, "maximum-scale", StringComparison.Ordinal))
            {
                return;
            }

            double scale;
            if (!double.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out scale))
            {
                return;
            }

            if (scale < SmallestMaximumScale)
            {
                findings.Add(RuleSupport.Failed(
                    Rule,
                    document,
                    context,
                    meta,
                    "The viewport tag caps zoom at maximum-scale=" + value
                    + ", below the 2 WCAG requires. Remove maximum-scale or raise it to 2 or more."));
            }
        }
    }
}
