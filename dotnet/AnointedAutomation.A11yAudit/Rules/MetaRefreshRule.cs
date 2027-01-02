// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Globalization;
using AnointedAutomation.A11yAudit.Html;

using static AnointedAutomation.A11yAudit.Rules.FormElements;

namespace AnointedAutomation.A11yAudit.Rules
{
    /// <summary>WCAG 2.2.1: a page must not reload itself on a timer short of twenty hours.</summary>
    internal sealed class MetaRefreshRule : PageRuleBase
    {
        /// <summary>The longest delay, in seconds, that WCAG allows before a page may move by itself.</summary>
        private const int LongestAutomaticDelay = 72000;

        /// <summary>Creates the rule.</summary>
        internal MetaRefreshRule()
            : base(
                "meta-refresh",
                new[] { "2.2.1" },
                A11yLevel.A,
                A11yImpact.Critical,
                "Remove the meta refresh tag, or give a person a way to turn the refresh off.",
                "https://www.w3.org/WAI/WCAG22/Understanding/timing-adjustable")
        {
        }

        /// <summary>Reports every timed meta refresh below 72000 seconds.</summary>
        /// <param name="document">The parsed page.</param>
        /// <param name="context">The page being audited.</param>
        /// <returns>One finding per timed refresh.</returns>
        public override IReadOnlyList<A11yFinding> Evaluate(HtmlDocument document, PageContext context)
        {
            List<A11yFinding> findings = new List<A11yFinding>();
            foreach (HtmlElement meta in Elements(document, "meta"))
            {
                string? httpEquiv = meta.GetAttribute("http-equiv");
                if (httpEquiv == null || !string.Equals(httpEquiv.Trim(), "refresh", StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                string? content = meta.GetAttribute("content");
                if (content == null)
                {
                    continue;
                }

                int seconds;
                if (!TryReadDelay(content, out seconds))
                {
                    continue;
                }

                if (seconds <= 0 || seconds >= LongestAutomaticDelay)
                {
                    continue;
                }

                findings.Add(RuleSupport.Failed(
                    Rule,
                    document,
                    context,
                    meta,
                    "This page reloads or moves by itself after " + seconds
                    + " seconds, so a person who reads slowly loses their place. Remove the refresh or let the person control it."));
            }

            return findings;
        }

        /// <summary>Reads the delay of a refresh content value.</summary>
        /// <param name="content">The content attribute, for example <c>30;url=/home</c>.</param>
        /// <param name="seconds">The delay in seconds.</param>
        /// <returns>True when the value starts with a whole number of seconds.</returns>
        private static bool TryReadDelay(string content, out int seconds)
        {
            seconds = 0;
            string trimmed = content.Trim();
            int end = 0;
            while (end < trimmed.Length && char.IsDigit(trimmed[end]))
            {
                end++;
            }

            if (end == 0)
            {
                return false;
            }

            return int.TryParse(
                trimmed.Substring(0, end),
                NumberStyles.Integer,
                CultureInfo.InvariantCulture,
                out seconds);
        }
    }
}
