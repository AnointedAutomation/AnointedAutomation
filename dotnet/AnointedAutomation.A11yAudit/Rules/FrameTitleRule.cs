// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using AnointedAutomation.A11yAudit.Html;

namespace AnointedAutomation.A11yAudit.Rules
{

    /// <summary>WCAG 4.1.2: a frame must have a title, so its purpose is announced.</summary>
    internal sealed class FrameTitleRule : PageRuleBase
    {
        /// <summary>Creates the rule.</summary>
        internal FrameTitleRule()
            : base(
                "frame-title",
                new[] { "4.1.2" },
                A11yLevel.A,
                A11yImpact.Serious,
                "Give the iframe a title attribute that names what it shows.",
                "https://www.w3.org/WAI/WCAG22/Understanding/name-role-value")
        {
        }

        /// <summary>Reports every <c>iframe</c> without a title.</summary>
        /// <param name="document">The parsed page.</param>
        /// <param name="context">The page being audited.</param>
        /// <returns>One finding per untitled frame.</returns>
        public override IReadOnlyList<A11yFinding> Evaluate(HtmlDocument document, PageContext context)
        {
            List<A11yFinding> findings = new List<A11yFinding>();
            foreach (HtmlElement frame in Elements(document, "iframe"))
            {
                string? title = frame.GetAttribute("title");
                if (title != null && title.Trim().Length > 0)
                {
                    continue;
                }

                findings.Add(RuleSupport.Failed(
                    Rule,
                    document,
                    context,
                    frame,
                    "This frame has no title, so a screen reader cannot say what it is. Add a title attribute."));
            }

            return findings;
        }
    }
}
